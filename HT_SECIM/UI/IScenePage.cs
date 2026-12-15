using HT_SECIM.Core;
using System.Collections.Generic;

namespace HT_SECIM.UI
{
    /// <summary>
    /// Sag panelde gosterilen, sahneye ozel kontrol sayfasi.
    /// Her sahnenin agaci farkli oldugu icin komutlari sayfanin kendisi uretir;
    /// gonderme isini Form1 + VizCommander yapar.
    /// </summary>
    /// <summary>
    /// "Sunu sahneye yazdim" diye komut bazinda kayit tutan sayfalar icin
    /// (meclis koltuk renkleri). Bir komut cozulemedigi icin gitmediyse sayfa
    /// yalnizca O komutun kaydini unutur; butun kaydi silip 600 koltugu
    /// bastan gondermeye gerek kalmaz.
    /// </summary>
    public interface IKomutTakibi
    {
        void Gitmedi(string komut);

        /// <summary>
        /// Sahne motorda DURUYOR ama neyin yazildigindan emin degiliz (baglanti
        /// koptu geldi, toplu gonderim yarida kaldi). Sifirla'dan farki: sahne
        /// tasarim haline donmedi, onceki yazilanlar hala ekranda olabilir.
        /// </summary>
        void HafizayiSil();
    }

    public interface IScenePage
    {
        /// <summary> Sayfanin bagli oldugu sahne. </summary>
        SceneInfo Scene { set; get; }

        /// <summary>
        /// HAZIRLA sirasinda sahneye yazilacak komutlar.
        /// Ornek: "RENDERER*MAIN_LAYER*TREE*BASLIK*FUNCTION*GeomText*text SET ADANA"
        /// </summary>
        List<string> VeriKomutlari();

        /// <summary> Sayfa ekrana geldiginde cagrilir (veri tazeleme icin). </summary>
        void SayfaAcildi();

        /// <summary>
        /// API'den yeni veri geldi. Kurulmus sayfa kutularini secili il /
        /// secim setine gore veriden yeniden doldurur; yayina VER ile gider.
        /// </summary>
        void VeriYenilendi();

        /// <summary>
        /// HAZIRLA'da, sahne motora yeni yuklendikten hemen sonra cagrilir.
        /// Sahne o anda tasarim halinde oldugu icin sayfanin "sunu zaten yazmistim"
        /// diye tuttugu bilgiler gecersizdir; burada birakilir.
        ///
        /// Yalnizca gereksiz komutu elemek icin durum tutan sayfalar doldurur;
        /// digerleri bos birakir.
        /// </summary>
        void Sifirla();
    }
}
