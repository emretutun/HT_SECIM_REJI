using System;
using System.Collections.Generic;
using System.Threading;

namespace HT_SECIM.Core
{
    public delegate void OnReceivedEnEvent(VizEngine engine, string msg);
    public delegate void OnConnectedEnEvent(VizEngine engine);
    public delegate void OnDisconnectedEnEvent(VizEngine engine);
    public delegate void OnLogEnEvent(VizEngine engine, string msg);
    public delegate void OnReddedildiEnEvent(VizEngine engine, string msg);

    /// <summary>
    /// Viz Engine komut protokolu katmani.
    /// Her komutun basina bir islem numarasi yazilir, Engine cevabi "&lt;no&gt; &lt;cevap&gt;" olarak doner.
    /// </summary>
    public class VizEngine
    {
        private readonly VizClient client = new VizClient();
        private int uniqueResponseCode = 0;

        private readonly object kodKilidi = new object();

        /// <summary> Cevabi beklenen komutlar: islem numarasi -> bekleyen istek </summary>
        private readonly Dictionary<int, BekleyenIstek> bekleyenler = new Dictionary<int, BekleyenIstek>();

        private class BekleyenIstek
        {
            public readonly ManualResetEventSlim Sinyal = new ManualResetEventSlim(false);
            public string Cevap;
        }

        public event OnConnectedEnEvent OnConnected;
        public event OnDisconnectedEnEvent OnDisconnected;
        public event OnReceivedEnEvent OnReceived;
        public event OnLogEnEvent OnLog;

        /// <summary>
        /// Engine, cevabini KIMSENIN BEKLEMEDIGI bir komutu reddetti
        /// ("ERROR ..."). Veri komutlari yuzlerce olabildigi icin tek tek
        /// beklenmiyor; reddedilenler buradan duyuruluyor ki operator
        /// log'a bakmadan gorsun. Arka plan thread'inde tetiklenir.
        /// </summary>
        public event OnReddedildiEnEvent OnReddedildi;

        public int ID { set; get; }
        public string Name { set; get; } = "";

        public string IP
        {
            get { return client.IP; }
            set { client.IP = value; }
        }

        public int Port
        {
            get { return client.Port; }
            set { client.Port = value; }
        }

        public bool AutoReconnect
        {
            get { return client.AutoReconnect; }
            set { client.AutoReconnect = value; }
        }

        public bool isConnected { get { return client.isConnected; } }

        public VizEngine()
        {
            client.OnConnected += ClientConnected;
            client.OnDisconnected += ClientDisconnected;
            client.OnReceived += ClientReceived;
            client.OnLog += ClientLog;
        }

        /// <summary> Loglarda gorunecek engine etiketi </summary>
        public string Tag
        {
            get { return (string.IsNullOrEmpty(Name) ? "ENGINE" : Name) + " " + IP + ":" + Port; }
        }

        private void ClientConnected()
        {
            CLog.Log("ENGINE BAGLANDI", "", Tag);
            if (OnConnected != null) OnConnected(this);
        }

        private void ClientDisconnected()
        {
            CLog.Log("ENGINE BAGLANTI KESILDI", "", Tag);
            if (OnDisconnected != null) OnDisconnected(this);
        }

        private void ClientReceived(string msg)
        {
            // Engine hatalari ayrintili log kapaliyken de gorunsun.
            if (msg != null && msg.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) >= 0)
                CLog.Error("ENGINE HATASI", msg + "  <--[" + Tag + "]");
            else
                CLog.Response(Tag, msg);

            bool bekleyenVardi = CevabiEslestir(msg);

            // Bekleyeni olan cevabi gonderen taraf kendisi degerlendiriyor
            // (keyframe adi yoklamasi gibi sorgularda "ERROR" beklenen bir cevap).
            if (!bekleyenVardi && HataMi(msg) && OnReddedildi != null) OnReddedildi(this, msg);

            if (OnReceived != null) OnReceived(this, msg);
        }

        /// <summary> Cevap "&lt;no&gt; &lt;icerik&gt;" seklinde gelir; numarayi bekleyen varsa ona teslim et. </summary>
        private bool CevabiEslestir(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return false;

            int bosluk = msg.IndexOf(' ');
            string noMetni = (bosluk < 0) ? msg : msg.Substring(0, bosluk);

            int no;
            if (!int.TryParse(noMetni, out no)) return false;

            BekleyenIstek istek;
            lock (bekleyenler)
            {
                if (!bekleyenler.TryGetValue(no, out istek)) return false;
                bekleyenler.Remove(no);
            }

            istek.Cevap = (bosluk < 0) ? "" : msg.Substring(bosluk + 1);
            istek.Sinyal.Set();
            return true;
        }

        /// <summary> Engine'in ret cevabi mi? ("ERROR &lt;komut&gt; : sebep") </summary>
        public static bool HataMi(string cevap)
        {
            return cevap != null && cevap.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Komutlari ARKA ARKAYA gonderir, sonra hepsinin cevabini bekler.
        ///
        /// Once hepsi gidiyor, beklemek sonra: "gorunur yap + animasyonu baslat"
        /// gibi ciftler araya kare girmeden ayni anda islenmeli; her komuttan
        /// sonra cevap beklenseydi aralarina bir kare girerdi.
        ///
        /// Donen dizide her komutun cevabi durur; cevap gelmediyse (zaman
        /// asimi) ya da komut hic gonderilmediyse null. hepsiGitti: komutlarin
        /// tamami sokete yazilabildi mi.
        /// </summary>
        public string[] SendAllAndWait(IList<string> commands, int timeoutMs, out bool hepsiGitti)
        {
            hepsiGitti = true;

            string[] cevaplar = new string[commands == null ? 0 : commands.Count];
            if (cevaplar.Length == 0) return cevaplar;

            if (!client.isConnected && !client.Connect())
            {
                hepsiGitti = false;
                return cevaplar;
            }

            int[] kodlar = new int[cevaplar.Length];
            BekleyenIstek[] istekler = new BekleyenIstek[cevaplar.Length];

            for (int i = 0; i < cevaplar.Length; i++)
            {
                int kod;
                lock (kodKilidi)
                {
                    kod = uniqueResponseCode++;
                    if (uniqueResponseCode > 9999) uniqueResponseCode = 0;
                }

                BekleyenIstek istek = new BekleyenIstek();
                lock (bekleyenler) bekleyenler[kod] = istek;

                if (!client.Send(kod.ToString() + " " + commands[i]))
                {
                    lock (bekleyenler) bekleyenler.Remove(kod);
                    CLog.Error("KOMUT GONDERILEMEDI", commands[i], Tag);
                    hepsiGitti = false;
                    break;   // baglanti gitti; kalanlari denemenin anlami yok
                }

                CLog.Command(Tag, commands[i]);

                kodlar[i] = kod;
                istekler[i] = istek;
            }

            DateTime sonAn = DateTime.UtcNow.AddMilliseconds(timeoutMs);

            for (int i = 0; i < cevaplar.Length; i++)
            {
                if (istekler[i] == null) continue;

                int kalan = (int)(sonAn - DateTime.UtcNow).TotalMilliseconds;
                if (kalan < 0) kalan = 0;

                if (istekler[i].Sinyal.Wait(kalan))
                {
                    cevaplar[i] = istekler[i].Cevap ?? "";
                }
                else
                {
                    lock (bekleyenler) bekleyenler.Remove(kodlar[i]);
                    CLog.Error("KOMUT CEVAPSIZ KALDI", commands[i], Tag);
                }
            }

            return cevaplar;
        }

        private void ClientLog(string msg)
        {
            CLog.Debug("VIZCLIENT", Tag + " | " + msg);
            if (OnLog != null) OnLog(this, msg);
        }

        public bool Connect()
        {
            return client.Connect();
        }

        public bool Connect(EngineInfo info)
        {
            Name = info.Name;
            IP = info.IP;
            Port = info.Port;
            return client.Connect();
        }

        public void Disconnect()
        {
            client.Disconnect();
        }

        /// <summary> Cevabi onemsemeden komut gonderir. </summary>
        public int Send(string command)
        {
            return SendPack(command, -1);
        }

        /// <summary>
        /// Komut listesini tek pakette gonderir; engine hepsini ayni karede isler.
        /// Veri yazma + director tetikleme gibi birlikte olmasi gereken islerde kullanilir.
        /// </summary>
        public bool SendMany(List<string> commands)
        {
            if (commands == null || commands.Count == 0) return true;

            if (!client.isConnected && !client.Connect()) return false;

            List<string> paketler = new List<string>();

            foreach (string command in commands)
            {
                if (string.IsNullOrEmpty(command)) continue;

                paketler.Add("-1 " + command);
                CLog.Command(Tag, command);
            }

            return client.SendMany(paketler);
        }

        /// <summary> Cevabi takip edilecek komut gonderir, donen numara ile eslesir. </summary>
        public int SendWithResponse(string command)
        {
            return SendPack(command, 0);
        }

        /// <summary>
        /// Komutu gonderir ve cevabini bekler. Zaman asiminda null doner.
        /// Sahne agaci / stage sorgulari gibi cevabina ihtiyac duydugumuz komutlar icin.
        /// </summary>
        public string SendAndWait(string command, int timeoutMs)
        {
            if (string.IsNullOrEmpty(command)) return null;

            if (!client.isConnected && !client.Connect()) return null;

            int kod;
            BekleyenIstek istek = new BekleyenIstek();

            lock (kodKilidi)
            {
                kod = uniqueResponseCode++;
                if (uniqueResponseCode > 9999) uniqueResponseCode = 0;
            }

            lock (bekleyenler) bekleyenler[kod] = istek;

            if (!client.Send(kod.ToString() + " " + command))
            {
                lock (bekleyenler) bekleyenler.Remove(kod);
                CLog.Error("KOMUT GONDERILEMEDI", command, Tag);
                return null;
            }

            CLog.Command(Tag, command);

            bool geldi = istek.Sinyal.Wait(timeoutMs);

            if (!geldi)
            {
                lock (bekleyenler) bekleyenler.Remove(kod);
                CLog.Error("KOMUT CEVAPSIZ KALDI", command, Tag);
                return null;
            }

            return istek.Cevap;
        }

        private int SendPack(string command, int proccessCode)
        {
            if (string.IsNullOrEmpty(command)) return -1;

            if (!client.isConnected)
            {
                if (!client.Connect()) return -1;
            }

            if (proccessCode == -1)
            {
                if (client.Send("-1 " + command))
                    CLog.Command(Tag, command);
                else
                    CLog.Error("KOMUT GONDERILEMEDI", command, Tag);
                return -1;
            }

            int code;
            lock (kodKilidi)
            {
                code = uniqueResponseCode++;
                if (uniqueResponseCode > 9999) uniqueResponseCode = 0;
            }

            if (!client.Send(code.ToString() + " " + command))
            {
                CLog.Error("KOMUT GONDERILEMEDI", command, Tag);   
                return -1;
            }

            CLog.Command(Tag, command);              
            return code;
        }
    }
}