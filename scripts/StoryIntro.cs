using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[System.Serializable]
public class StorySpeaker
{
    public string name;       // örn. "Elif", "Defne", "Kaan"
    public Sprite portrait;   // yuvarlak çerçevede görünen yüz (boşsa çerçeve gizlenir)
}

[System.Serializable]
public class StoryActor
{
    [Tooltip("Etiketlerde kullanılan ad (küçük harf): anne, baba, kaan")]
    public string id;
    [Tooltip("Tam boy, şeffaf arka planlı PNG")]
    public Sprite sprite;
    [Tooltip("Sahnedeki dünya koordinatı (Elif'in yanında bir yer)")]
    public Vector2 position;
    public float scale = 1f;
    public int sortingOrder = 2;
    public bool flipX;

    [System.NonSerialized] public SpriteRenderer sr;
    [System.NonSerialized] public float alpha;
    [System.NonSerialized] public float target;
}

/// <summary>
/// Hikaye sahnesi. Aynı sahne üç hikâyeyi oynatır: Giriş (Intro), Ara hikâye (Mid), Final.
/// Hangisinin oynayacağını DayPlanner'daki StoryMilestones belirler (StoryIntro.RequestedKind).
/// Doğrudan bu sahneyi açarsan Inspector'daki "Kind" kullanılır.
///
/// Cümle formatı:   Konuşan|Metin|etiketler
///   Etiketler (virgülle, hepsi isteğe bağlı):
///     smile / sad / idle  → Elif'in yüz ifadesi (sadece o cümle için; yazılmazsa idle)
///     bg0 / bg1 / bg2     → arka planı "Backgrounds" listesindeki sıraya göre değiştirir (kalıcıdır)
///     req:skin / req:hair / req:glasses / req:weight / req:outfit
///                         → satır SADECE o dönüşüm tamamlandıysa gösterilir
///     not:skin ...        → satır SADECE o dönüşüm tamamlanmadıysa gösterilir
///     show:anne / show:baba / show:kaan  → o karakterin görseli sahnede yumuşakça belirir (Actors listesi)
///     hide:anne ... / hide:all           → karakter(ler) yumuşakça kaybolur
///   Örnek:  Defne|Gözlüğün nerede?|smile,req:glasses
///   Son satırda req/not KULLANMA (Başla/Devam butonu son satırda çıkar).
///
/// Gözlük: Bu script gözlüğe karışmaz. Elif'in üstündeki GlassesOffLayer, LookTracker.GlassesRemoved
/// true olunca gözlüksüz göz katmanını kendisi gösterir. Hikâye satırlarındaki req:glasses de aynı veriden okunur.
///
/// DefaultExecutionOrder(-100): Intro'da sıfırlama (LookProgress.ResetAll vb.) LookVisual / SkinOverlay
/// çalışmadan ÖNCE yapılsın, Elif yeni oyunda eski hâliyle bir an bile görünmesin.
/// </summary>
[DefaultExecutionOrder(-100)]
public class StoryIntro : MonoBehaviour
{
    public static bool IsShowing { get; private set; }
    /// <summary>StoryTrigger bunu ayarlar; sahne açılınca okunur ve temizlenir.</summary>
    public static StoryKind? RequestedKind;

    [Header("Hangi hikâye")]
    [SerializeField] StoryKind kind = StoryKind.Intro;
    [SerializeField] string nextSceneAfterStory = "DayPlanner";
    [SerializeField] string nextSceneAfterFinal = "DayPlanner";

    [Header("İçerik")]
    [SerializeField] string chapterTitle = "Bölüm 1  ·  Mezuniyete 2 ay";
    [SerializeField] string midChapterTitle = "Bölüm 2  ·  Yarı yol";
    [SerializeField] string finalChapterTitle = "Final  ·  Mezuniyet günü";
    [SerializeField] string defaultSpeaker = "Elif";
    [SerializeField] string startButtonText = "Başla";
    [SerializeField] string midButtonText = "Devam";
    [SerializeField] string finalButtonText = "Bitir";

    [SerializeField] bool dialogAtTop = true;

    [Header("Sahne")]
    [SerializeField] SpriteRenderer characterRenderer;   // Elif'in YÜZ/KAFA sprite'ı (Head objesi)
    [SerializeField] Sprite spriteIdle;                  // boşsa sahnedeki mevcut sprite kullanılır
    [SerializeField] Sprite spriteSmile;
    [SerializeField] Sprite spriteSad;
    [Header("Arka plan")]
    [SerializeField] SpriteRenderer backgroundRenderer;  // bg_campus_0
    [SerializeField] Sprite[] backgrounds;               // 0: kampüs, 1: oda ...

    [Header("Sahne karakterleri (anne, baba, Kaan görselleri)")]
    [SerializeField] StoryActor[] actors;
    [SerializeField] float actorFadeSeconds = 0.5f;

    [Header("Konuşanlar")]
    [SerializeField] StorySpeaker[] speakers;

    [Header("UI görselleri (ui_kit/ui klasöründen)")]
    [SerializeField] Sprite panelDialogSprite;   // panel_dialog
    [SerializeField] Sprite nametagSprite;       // nametag
    [SerializeField] Sprite portraitFrameSprite; // portrait_frame
    [SerializeField] Sprite ribbonSprite;        // ribbon_header
    [SerializeField] Sprite buttonSprite;        // btn_primary_normal

    [Header("Yazı")]
    [SerializeField] float charsPerSecond = 45f;
    [SerializeField] Font bodyFont;
    [SerializeField] int bodyFontSize = 34;
    [SerializeField] FontStyle bodyFontStyle = FontStyle.Normal;
    [SerializeField] Color bodyTextColor = new Color(0.30f, 0.18f, 0.18f);
    [SerializeField] bool bodyOutline = false;
    [SerializeField] Color bodyOutlineColor = new Color(0.30f, 0.15f, 0.15f, 1f);

    [Header("Giriş hikâyesi (Bölüm 1)")]
    [SerializeField, TextArea(2, 4)]
    string[] lines =
    {
        // ---------- SAHNE 1: Kampüs, sabah ----------
        "Anlatıcı|Nisan sonu. Kampüsün çınarları yeşermiş, ama Elif'in başı hep önde.|bg0",
        "Anlatıcı|Mezuniyete tam iki ay var.",
        "Elif|İki ay... Tez teslimi, finaller, iş başvuruları. Nefes alacak vakit yok.",
        "Elif|Dün gece yine üçe kadar uyuyamadım. Gözlerimin altına bak, mor mor...|sad",
        "Elif|Neyse. Derse geç kalmayayım.",
        "Defne|Elif! Dur, koşma, ben de geliyorum!",
        "Anlatıcı|Bu Defne. Dört yıldır Elif'in en yakın arkadaşı.",
        "Defne|Bu halin ne böyle? Yine sabaha kadar tez mi yazdın?",
        "Elif|Biraz... Hepsi birikti Defne. Ders, tez, her şey.|sad",
        "Defne|Hadi kantine gidelim, yüzün bembeyaz olmuş. Bir şeyler yersin.",
        "Elif|Yok, kantin kalabalık olur... Şey, daha sonra belki.|sad",
        "Defne|Yine mi kaçıyorsun? Dönem başından beri hiçbir yere gelmiyorsun.",
        "Elif|Çünkü nasıl göründüğümü biliyorum. İnsanlar da görüyor.|sad",

        // ---------- SAHNE 2: Kaan ----------
        "Anlatıcı|Tam o sırada binanın kapısından biri çıkıyor. Elif'in kalbi bir an duruyor.",
        "Anlatıcı|Kaan. İki yıldır aynı bölümdeler. Elif'in kimseye söylemediği bir sırrı var: Kaan'dan hoşlanıyor.",
        "Elif|Neden şimdi çıkıyor ki... Hem de bu halimle.|sad",
        "Kaan|Merhaba Elif! Merhaba Defne!",
        "Defne|Selam Kaan! Tez nasıl gidiyor?",
        "Kaan|Ucu ucuna yetiştiriyorum. Bu arada Elif, geçen haftaki sunumunda slaytların çok güzeldi, gerçekten.",
        "Elif|A... teşekkürler. Ama sunumun kendisi pek güzel değildi. Ortasında donup kaldım.|sad",
        "Kaan|Herkes bir yerde takılır. Önemli olan sonra ne yaptığın.|smile",
        "Elif|Önemli olan sonra ne yaptığın... Bunu hiç kimse bana böyle söylememişti.|smile",
        "Kaan|Neyse, yetişmem lazım. Görüşürüz kızlar!",
        "Defne|Elif, yüzün kıpkırmızı oldu. Bir şey söylemeyecek misin?",
        "Elif|Defne! Hayır... Bir şey yok. Hadi derse.|smile",

        // ---------- SAHNE 3: Selin ve grubu ----------
        "Anlatıcı|Ama güzel an uzun sürmüyor. Arkalarından kıkırtılar geliyor.",
        "Selin|Ooo, kimler varmış. Sunumda donup kalan kız!|sad",
        "Selin|Slaytlar güzeldi ama sen sanki orada yoktun. Hayalet gibiydin.|sad",
        "Ceren|Yüzündeki şeylere bak... Bir şey de sürsene yahu.|sad",
        "Defne|Selin, yeter! Gerçekten çok ayıp ediyorsunuz.",
        "Selin|Sakin ol, şaka yapıyoruz. Zaten mezuniyet fotoğrafında hepimiz görürüz sonuçta.|sad",
        "Anlatıcı|Grup gülerek uzaklaşıyor. Elif olduğu yerde kalakalıyor. Neyse ki Kaan gitmişti. Ya da öyle umuyor.",
        "Elif|Belki haklılar... Aynaya bakmayı bırakalı çok oldu.|sad",
        "Defne|Hayır, haklı değiller. Ama sen de kendine hiç bakmıyorsun, bunu kabul etmelisin.",
        "Elif|...|sad",
        "Defne|Bu akşam bize gel. Sadece bir kahve. Söz, kimse bir şey demeyecek.",
        "Elif|Bakarım Defne. Teşekkürler.|sad",

        // ---------- SAHNE 4: Akşam, oda ----------
        "Anlatıcı|Akşam. Elif odasında, ışıklar loş. Dışarıdan çay bardaklarının sesi geliyor.|bg1",
        "Anlatıcı|Telefon çalıyor. Ekranda Annem yazıyor.",
        "Anne|Kızım! Mezuniyete iki ay kaldı. Babanla fotoğrafçı da tutacağız, elbiseni de birlikte bakalım mı?",
        "Elif|Anne, daha çok erken... Çok yoğunum.|sad",
        "Anne|Biliyorum yavrum. Ama seninle şimdiden çok gurur duyuyoruz. Kendine iyi bak, olur mu?",
        "Elif|Gurur mu? Beni böyle görseler...|sad",
        "Anlatıcı|Telefon kapanıyor. Elif ayna masanın köşesinde duruyor ama haftalardır ona dönüp bakmamış.",
        "İç ses|Mezuniyet fotoğrafında böyle mi çıkacaksın? Selin haklıydı.|bg1",
        "İç ses|Zaten yapamazsın. Neden uğraşıyorsun? Sunumda da donmuştun.",
        "Elif|Dur. Bu cümleyi içimde kaç kere duydum...|sad",
        "Elif|Kaan'ın dediği gibi: önemli olan sonra ne yaptığın.",
        "Elif|Ailem gelecek. Onların beni gururla görmesini istiyorum. Ama önce ben kendimi görmek istiyorum.",
        "Elif|Küçük adımlarla başlayacağım. Su içmek, uyumak, kendime bakmak.|smile",
        "Elif|Selin'e, Kaan'a ya da kimseye kanıtlamak için değil. Kendim için.|smile",
        "Elif|İki ay yeter mi bilmiyorum. Ama denemeden bırakmayacağım.|smile",
        "Anlatıcı|Elif kararını verdi. Şimdi sıra senin: düşen iyi alışkanlıkları yakala.",
        "Anlatıcı|Burger, şeker, duman, stres, telefon ve yüze dokunan eller seni geri çeker. Dikkatli ol!",
        "Elif|Bana yardım eder misin? Hadi, başlayalım!|smile"
    };

    [Header("Ara hikâye (2 dönüşüm tamamlanınca)")]
    [SerializeField, TextArea(2, 4)]
    string[] midLines =
    {
        "Anlatıcı|Birkaç hafta geçti. Mayıs ortası. Kampüste bahar tam yerleşmiş.|bg0,smile",
        "Anlatıcı|Elif hâlâ yoğun, ama bu sabah aynaya bakarken ilk kez irkilmedi.|smile",
        "Elif|Henüz bitmedi. Ama bir şeyler değişiyor... Bunu hissediyorum.|smile",
        "Defne|Elif! Dur, bir bakayım sana.|smile",

        "Defne|Saçların! Hep o dağınık kıvırcıklar vardı, şimdi bakımlı, parlak... Çok yakışmış.|smile,req:hair",
        "Elif|Her sabah fırçalıyorum artık. Yani... en azından denemeye çalışıyorum.|smile,req:hair",
        "Defne|Yüzün de ne kadar düzelmiş! Sivilceler neredeyse yok olmuş.|smile,req:skin",
        "Elif|Bol su, düzenli uyku, bir de cildime bakmak. Basit ama işe yarıyor.|smile,req:skin",
        "Defne|Dur, gözlüğün nerede? Seni hiç gözlüksüz görmemiştim. Gözlerin ne kadar güzelmiş!|smile,req:glasses",
        "Elif|Dışarı çıkıp güneşi görmeye başlayınca gözlüğü yavaş yavaş bıraktım.|smile,req:glasses",
        "Defne|Merdivenleri koşarak çıktın, nefes bile nefese kalmadın! Spor yapıyorsun, değil mi?|smile,req:weight",
        "Elif|Biraz yürüyüş, biraz spor... Kendimi daha hafif hissediyorum.|smile,req:weight",
        "Defne|Bu yeni tarz da çok yakışmış sana. Eskisi gibi kendini saklamıyorsun artık.|smile,req:outfit",
        "Elif|Kıyafet seçmek için aynanın karşısında vakit geçirdim. Ve hoşuma gitti.|smile,req:outfit",

        "Anlatıcı|O sırada arkalarından tanıdık bir ses geliyor.",
        "Kaan|Elif! Bugün çok ışıl ışıl görünüyorsun. Bir şey mi oldu?|smile",
        "Elif|Ben... yani... Sadece kendime biraz vakit ayırıyorum.|smile",
        "Kaan|İyi ki. Tez savunman için bir şeyler hazırladın mı? İstersen birlikte çalışabiliriz.|smile",
        "Defne|Elif, kabul et!|smile",
        "Elif|Olur... Olur tabii!|smile",

        "Anlatıcı|Uzaktan Selin ile Ceren bu sahneyi izliyor.|idle",
        "Ceren|Bak bak, Elif'e ne olmuş böyle?|idle",
        "Selin|Hmm... Fena değil. Ama mezuniyete daha var. Bakalım ne kadar sürecek.|idle",
        "Elif|Birkaç hafta önce bu söz beni yıkardı. Ama şimdi...|idle",
        "Elif|Kimseye bir şey kanıtlamam gerekmiyor, Selin. Ben sadece devam edeceğim.|smile",
        "Selin|...Neyse. Kolay gelsin.|idle",

        "Anlatıcı|Akşam. Elif odasında. Ayna masanın köşesinde, bu kez toz yok. Çünkü her gün bakıyor.|bg1,smile",
        "İç ses|Peki ya bırakırsan? Eski hâline dönersen?|idle",
        "Elif|Bırakmayacağım. İki ay yeter mi bilmiyorum, ama buraya kadar geldim.|smile",
        "Anne|Sesin çok farklı geliyor yavrum. Daha neşelisin.|smile",
        "Elif|Biraz değişiyorum anne. İyi ki değişiyorum.|smile",
        "Anlatıcı|Henüz yolun yarısı. Geri kalan alışkanlıkları da yakala!|smile",
        "Elif|Hadi, devam edelim!|smile"
    };

    [Header("Final hikâyesi (5 dönüşüm tamamlanınca)")]
    [SerializeField, TextArea(2, 4)]
    string[] finalLines =
    {
        // ---------- SAHNE 1: Mezuniyet sabahı, oda ----------
        "Anlatıcı|Haziran'ın ilk haftası. Mezuniyet sabahı. Perdenin aralığından içeri yumuşak bir ışık süzülüyor.|bg1,smile",
        "Anlatıcı|Elif aynanın karşısında duruyor. İki ay önce bakmaktan kaçındığı o ayna, bu sabah ona sessizce bakıyor.|idle",
        "Elif|İki ay önce kendi gözlerimin içine bile bakamıyordum.|idle",
        "Elif|Şimdi bakabiliyorum. Yorgunsam da heyecanlıysam da, bu yüz benim.|smile",
        "İç ses|Bunu sen yaptın. Kimse senin yerine yapmadı.|smile",
        "Elif|Küçük adımlar. Bir bardak su, erken yatmak, yürüyüşe çıkmak, aynaya bakmak. Tek tek.|smile",
        "Elif|Kimseye kanıtlamak için değildi. Sadece kendime iyi gelmek istedim.|smile",
        "Anlatıcı|Kapının ardından annesinin sesi geliyor. Sesinde belli belirsiz bir titreme var.|idle",
        "Anne|Elif, kızım, hazır mısın? Baban arabada bekliyor. Yok yok, acele etme. Ben buradayım.|smile",
        "Elif|Geliyorum anne.|smile",

        // ---------- SAHNE 2: Kampüs, arkadaşlar ----------
        "Anlatıcı|Kampüs. Cübbeler, kepler, kahkahalar. İnsanlar birbirine sarılıyor, fotoğraf çekiyor.|bg0,smile",
        "Defne|Elif! Dur, bir bakayım sana.|smile",
        "Defne|Ağlamayacaktım ama... yapamıyorum.|smile",
        "Elif|Defne, ben de zor tutuyorum kendimi.|smile",
        "Defne|İki ay önce kantine gel desem kaçıyordun. Şimdi karşımda dimdik duruyorsun.|smile",
        "Elif|O akşam beni evine çağırmasaydın bu kapıdan çıkamazdım. Teşekkür ederim, gerçekten.|smile",
        "Defne|Ben sadece yanında oturdum. Asıl işi sen yaptın.|smile",
        "Anlatıcı|Tam o sırada Selin ile Ceren yaklaşıyor. Bu kez gülüşme yok. Selin'in adımları çekingen.|idle",
        "Selin|Elif... Bir dakikan var mı?|idle",
        "Selin|Geçen dönem sana söylediklerim şaka değildi. Haksızlıktı. Özür dilerim.|idle",
        "Ceren|Ben de. Susup izlemem de yanlıştı.|idle",
        "Elif|Hepimiz bazen yanlış şeyler söylüyoruz. Bunu söylemek kolay değil, teşekkür ederim.|smile",

        // ---------- SAHNE 3: Anne ve baba ----------
        "Anlatıcı|Kalabalığın arasından iki tanıdık yüz çıkıyor. Anne elinde bir buketle, baba ise gözlerini Elif'ten ayıramadan.|show:anne,show:baba,smile",
        "Anne|Kızım...|smile",
        "Anne|Seni böyle görünce... Ne diyeceğimi bilemiyorum.|smile",
        "Elif|Anne, ağlama. Ben de başlayacağım.|smile",
        "Anne|Telefonda sesin hep yorgun geliyordu. Şimdi bak, gözlerin gülüyor. Bir annenin duymak isteyeceği tek şey bu.|smile",
        "Baba|Ben pek konuşmam, bilirsin. Ama bugün susmak istemiyorum.|idle",
        "Baba|Her sabah işe giderken seni düşündüm. İyi misin, yoruluyor musun diye. Bugün seni görünce içim rahatladı.|smile",
        "Baba|Diploma güzel bir şey. Ama bu yolda kendine sahip çıkman... Seninle gurur duyuyorum, Elif.|smile",
        "Elif|Baba...|smile",
        "Elif|Sözleriniz hep yanımdaydı. Bazen sesiniz içimden geliyordu, devam et diyordu. Çok teşekkür ederim.|smile",
        "Anne|Gel buraya.|smile",
        "Anlatıcı|Anne ve baba Elif'e sıkıca sarılıyor. Elif'in gözünden bir damla süzülüyor ama yüzünde huzurlu bir gülümseme var.|smile",

        // ---------- SAHNE 4: Kaan ----------
        "Anlatıcı|Tören sona eriyor. Kalabalık yavaş yavaş dağılırken, arkadan tanıdık bir ses geliyor.|hide:all,idle",
        "Kaan|Elif.|show:kaan,smile",
        "Elif|Kaan... Merhaba. Tebrik ederim.|smile",
        "Kaan|Sana da. Aslında seni bulmak için bütün kalabalığı dolaştım.|smile",
        "Elif|Beni mi?|smile",
        "Anlatıcı|Kaan derin bir nefes alıyor. Ellerini nereye koyacağını bilemiyor.|smile",
        "Kaan|Uzun zamandır sana bir şey söylemek istiyordum ama hep erteledim. Bugün ertelemek istemiyorum.|smile",
        "Kaan|Senden hoşlanıyorum, Elif. Bir süredir.|smile",
        "Elif|...|idle",
        "İç ses|Bu gerçek mi? Kaan bunu bana mı söylüyor?|idle",
        "Elif|Kaan, ben... Bunu değiştiğim için mi söylüyorsun? Son zamanlarda farklı göründüğüm için mi?|idle",
        "Kaan|Hayır. Hiç öyle değil.|smile",
        "Kaan|Sen o gün de güzeldin. Yorgun, başın önde yürüdüğün günlerde de. Sadece kendin göremiyordun.|smile",
        "Kaan|Her halinle güzelsin, Elif. Şimdi bunu sen de görüyorsun, o kadar.|smile",
        "Elif|Bunu hep birinden duymak istedim. Ama önce kendimden duymam gerekiyormuş.|smile",
        "Kaan|Benimle bir akşam yemeğine çıkar mısın? Mezuniyetten sonra, sadece ikimiz.|smile",
        "Elif|...|smile",
        "İç ses|İki ay önce olsaydı kaçardın. Ama artık cevabını biliyorsun.|smile",
        "Elif|Olur Kaan. Çok isterim.|smile",
        "Kaan|Gerçekten mi? Elim ayağım titriyor şu an.|smile",
        "Elif|Benim de. Ama güzel bir titreme bu.|smile",

        // ---------- SAHNE 5: Aile fotoğrafı ----------
        "Defne|Elif! Kaan! Neredesiniz? Herkes sizi bekliyor, fotoğraf zamanı!|show:anne,show:baba,smile",
        "Baba|Bu genç kim, Elif? Bize söyleyeceğin bir şey var mı?|smile",
        "Elif|Baba... Sonra anlatırım, söz.|smile",
        "Anne|Ben anladım zaten. Yeter ki gülsün kızım.|smile",
        "Anlatıcı|Fotoğrafçı herkesi sıraya diziyor. Anne, baba, Defne, Kaan ve ortada Elif.|smile",
        "Fotoğrafçı|Hazır mısınız? Bir, iki, üç.|smile",
        "Anlatıcı|Deklanşörün sesiyle birlikte Elif, yıllardır ilk kez bu kadar rahat ve içten gülümsüyor.|smile",
        "Anlatıcı|Çünkü mutlu görünmek için değil. Mutlu olduğu için.|smile",
        "Elif|İki ay önce kendimi saklıyordum. Şimdi tam olmak istediğim yerdeyim.|smile",
        "Anlatıcı|Elif'in hikâyesi burada bitmiyor. Ama o artık kendisiyle barışık.|smile",
        "Anlatıcı|Ona yardım ettiğin için teşekkürler!|smile"
    };

    // ---------- iç durum ----------
    string[] playLines;
    string activeTitle, activeButtonText;
    GameObject canvasGO;
    Text ribbonText, nameText, bodyText, hintText;
    RectTransform startButton, nametagRT, portraitRoot;
    Image portraitImage;
    RectTransform bodyRT;
    Coroutine typing;
    int index;
    string currentText = "";
    bool lineDone, waitingStart;

    static readonly Color BodyColor = new Color(0.30f, 0.18f, 0.18f);
    static readonly Color OutlineColor = new Color(0.30f, 0.15f, 0.15f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { IsShowing = false; RequestedKind = null; LookVisual.IgnoreOutfit = false; }

    void Awake()
    {
        if (RequestedKind.HasValue) { kind = RequestedKind.Value; RequestedKind = null; }

        // Giriş hikâyesinde kıyafet DEĞİŞMEZ: Elif başlangıç kıyafetiyle (LookVisual'daki yedek Stages) görünür.
        // Ara ve final hikâyelerinde seçili kıyafet giyilir.
        LookVisual.IgnoreOutfit = (kind == StoryKind.Intro);

        // Yeni oyun: Elif başlangıç hâliyle görünsün. Sıfırlama, satır süzmeden ve
        // LookVisual / SkinOverlay çalışmadan ÖNCE yapılır (bu script -100 sırada).
        if (kind == StoryKind.Intro)
        {
            GameProgress.Reset();
            SkinProgress.Reset();
            LookProgress.ResetAll();
            StoryMilestones.ResetAll();
        }

        string[] source = kind == StoryKind.Mid ? midLines : kind == StoryKind.Final ? finalLines : lines;
        playLines = FilterLines(source);
        if (playLines == null || playLines.Length == 0) return;

        activeTitle = kind == StoryKind.Mid ? midChapterTitle : kind == StoryKind.Final ? finalChapterTitle : chapterTitle;
        activeButtonText = kind == StoryKind.Mid ? midButtonText : kind == StoryKind.Final ? finalButtonText : startButtonText;

        IsShowing = true;
        StoryMilestones.StoryScene = SceneManager.GetActiveScene().name;   // DayPlanner buraya dönebilsin

        if (kind != StoryKind.Intro && characterRenderer != null)
        {
            // Ara/final hikâyesinde ifadeyi hikâye yönetir; Animator sprite'ı ezmesin
            var an = characterRenderer.GetComponent<Animator>();
            if (an != null) an.enabled = false;
            var cr = characterRenderer.GetComponent<CharacterReactions>();
            if (cr != null) cr.enabled = false;
        }

        if (characterRenderer != null && spriteIdle == null) spriteIdle = characterRenderer.sprite;
        BuildUI();
        BuildActors();
    }

    void Start()
    {
        if (!IsShowing) return;
        ShowLine(0);
    }

    void OnDestroy() { IsShowing = false; LookVisual.IgnoreOutfit = false; }

    // req:... / not:... etiketlerine göre satırları süz
    static string[] FilterLines(string[] source)
    {
        if (source == null) return null;
        var list = new List<string>();
        foreach (var line in source)
        {
            string[] parts = line.Split('|');
            bool ok = true;
            if (parts.Length >= 3)
            {
                foreach (var raw in parts[2].Split(','))
                {
                    string t = raw.Trim().ToLowerInvariant();
                    if (t.StartsWith("req:") && !StoryMilestones.Check(t.Substring(4))) ok = false;
                    else if (t.StartsWith("not:") && StoryMilestones.Check(t.Substring(4))) ok = false;
                }
            }
            if (ok) list.Add(line);
        }
        return list.ToArray();
    }

    // ---------- Akış ----------

    void ShowLine(int i)
    {
        index = i;
        lineDone = false;
        hintText.gameObject.SetActive(false);

        string[] parts = playLines[i].Split('|');
        string speaker = defaultSpeaker;
        string tags = "";
        if (parts.Length == 1) currentText = parts[0].Trim();
        else
        {
            speaker = parts[0].Trim();
            currentText = parts[1].Trim();
            if (parts.Length >= 3) tags = parts[2].Trim().ToLowerInvariant();
        }

        ApplyTags(tags);
        ApplySpeaker(speaker);

        if (typing != null) StopCoroutine(typing);
        typing = StartCoroutine(Type(currentText));
    }

    void ApplyTags(string tags)
    {
        string expression = "idle";
        foreach (var raw in tags.Split(','))
        {
            string t = raw.Trim();
            if (t == "smile" || t == "sad" || t == "idle") expression = t;
            else if (t.StartsWith("show:")) SetActor(t.Substring(5), true);
            else if (t.StartsWith("hide:")) SetActor(t.Substring(5), false);
            else if (t.StartsWith("bg") && int.TryParse(t.Substring(2), out int bg))
            {
                if (backgroundRenderer != null && backgrounds != null && bg >= 0 && bg < backgrounds.Length && backgrounds[bg] != null)
                    backgroundRenderer.sprite = backgrounds[bg];
            }
        }

        if (characterRenderer != null)
        {
            Sprite s = expression == "smile" ? spriteSmile : expression == "sad" ? spriteSad : spriteIdle;
            if (s == null) s = spriteIdle;
            if (s != null) characterRenderer.sprite = s;
        }
    }

    void ApplySpeaker(string speaker)
    {
        nameText.text = speaker;
        bool inner = speaker == "İç ses";
        bodyText.fontStyle = inner ? FontStyle.Italic : bodyFontStyle;

        Sprite portrait = null;
        if (speakers != null)
            foreach (var s in speakers)
                if (s != null && s.name == speaker) { portrait = s.portrait; break; }

        bool hasPortrait = portrait != null;
        portraitRoot.gameObject.SetActive(hasPortrait);
        if (hasPortrait) portraitImage.sprite = portrait;

        // Portre yoksa metin sola yaslanır
        bodyRT.anchorMin = new Vector2(hasPortrait ? 0.24f : 0.06f, bodyRT.anchorMin.y);
    }

    IEnumerator Type(string text)
    {
        bodyText.text = "";
        float shown = 0f;
        while (shown < text.Length)
        {
            shown += charsPerSecond * Time.unscaledDeltaTime;
            bodyText.text = text.Substring(0, Mathf.Min(text.Length, Mathf.FloorToInt(shown)));
            yield return null;
        }
        CompleteLine();
    }

    void CompleteLine()
    {
        if (typing != null) { StopCoroutine(typing); typing = null; }
        bodyText.text = currentText;
        lineDone = true;

        if (index >= playLines.Length - 1)
        {
            waitingStart = true;
            startButton.gameObject.SetActive(true);
            hintText.gameObject.SetActive(false);
        }
        else
        {
            hintText.gameObject.SetActive(true);
        }
    }

    void Finish()
    {
        IsShowing = false;
        // Giriş hikâyesinin sıfırlaması Awake'te yapıldı; ara ve final sadece "izlendi" diye işaretlenir
        if (kind != StoryKind.Intro) StoryMilestones.MarkSeen(kind);
        SceneManager.LoadScene(kind == StoryKind.Final ? nextSceneAfterFinal : nextSceneAfterStory);
    }

    void Update()
    {
        if (!IsShowing) return;

        UpdateActors();

        if (waitingStart && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Finish();
            return;
        }

        if (!PressedThisFrame(out Vector2 pos)) return;

        if (waitingStart)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(startButton, pos, null)) Finish();
            return;
        }

        if (!lineDone) CompleteLine();
        else ShowLine(index + 1);
    }

    static bool PressedThisFrame(out Vector2 pos)
    {
        pos = default;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pos = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pos = Mouse.current.position.ReadValue();
            return true;
        }
        return false;
    }

    // ---------- Sahne karakterleri (görsel olarak belirenler) ----------

    void BuildActors()
    {
        if (actors == null) return;
        foreach (var a in actors)
        {
            if (a == null || a.sprite == null || string.IsNullOrEmpty(a.id)) continue;
            var go = new GameObject("Actor_" + a.id);
            go.transform.position = new Vector3(a.position.x, a.position.y, 0f);
            go.transform.localScale = new Vector3(a.flipX ? -a.scale : a.scale, a.scale, 1f);
            a.sr = go.AddComponent<SpriteRenderer>();
            a.sr.sprite = a.sprite;
            a.sr.sortingOrder = a.sortingOrder;
            a.sr.color = new Color(1f, 1f, 1f, 0f);
            a.alpha = 0f;
            a.target = 0f;
        }
    }

    void SetActor(string id, bool visible)
    {
        if (actors == null) return;
        id = id.Trim().ToLowerInvariant();
        foreach (var a in actors)
        {
            if (a == null || a.sr == null) continue;
            if (id == "all" || a.id.Trim().ToLowerInvariant() == id)
                a.target = visible ? 1f : 0f;
        }
    }

    void UpdateActors()
    {
        if (actors == null) return;
        float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, actorFadeSeconds);
        foreach (var a in actors)
        {
            if (a == null || a.sr == null) continue;
            a.alpha = Mathf.MoveTowards(a.alpha, a.target, step);
            var c = a.sr.color; c.a = a.alpha; a.sr.color = c;
        }
    }

    // ---------- UI (kodla oluşturulur) ----------

    void BuildUI()
    {
        canvasGO = new GameObject("StoryCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(900, 1600);
        scaler.matchWidthOrHeight = 0.5f;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Transform root = canvasGO.transform;

        // Şerit (bölüm başlığı) - en üstte
        float ribbonW = 600f;
        float ribbonH = ribbonSprite != null ? ribbonW * ribbonSprite.rect.height / ribbonSprite.rect.width : 130f;
        var ribbon = MakeImage("Ribbon", root, ribbonSprite, new Color(0.85f, 0.40f, 0.35f));
        Place(ribbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(ribbonW, ribbonH));
        ribbonText = MakeText("Title", ribbon.transform, font, 36, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, true);
        Stretch(ribbonText.rectTransform, 0.08f, 0.1f, 0.92f, 0.9f);
        ribbonText.text = activeTitle;

        // Diyalog paneli
        float panelW = 860f;
        float panelH = panelDialogSprite != null ? panelW * panelDialogSprite.rect.height / panelDialogSprite.rect.width : 355f;
        var panel = MakeImage("Panel", root, panelDialogSprite, new Color(0.98f, 0.95f, 0.90f));
        if (dialogAtTop)
            Place(panel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(30f + ribbonH + 55f)), new Vector2(panelW, panelH));
        else
            Place(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(panelW, panelH));

        // Portre (yuvarlak maske + çerçeve)
        float frameW = 190f;
        float frameH = portraitFrameSprite != null ? frameW * portraitFrameSprite.rect.height / portraitFrameSprite.rect.width : frameW;
        var rootGO = new GameObject("Portrait", typeof(RectTransform));
        rootGO.transform.SetParent(panel.transform, false);
        portraitRoot = (RectTransform)rootGO.transform;
        Place(portraitRoot, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(85f, 25f), new Vector2(frameW, frameH));

        var maskImg = MakeImage("Mask", portraitRoot, null, Color.white);
        maskImg.sprite = MakeCircleSprite();
        Place(maskImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(frameW * 0.84f, frameH * 0.84f));
        maskImg.gameObject.AddComponent<Mask>().showMaskGraphic = false;

        portraitImage = MakeImage("Face", maskImg.transform, null, Color.white);
        portraitImage.preserveAspect = true;
        Stretch(portraitImage.rectTransform, 0f, 0f, 1f, 1f);

        var frame = MakeImage("Frame", portraitRoot, portraitFrameSprite, new Color(0.85f, 0.75f, 0.40f, 0.9f));
        Stretch(frame.rectTransform, 0f, 0f, 1f, 1f);
        frame.raycastTarget = false;

        // Ad etiketi
        float tagW = 300f;
        float tagH = nametagSprite != null ? tagW * nametagSprite.rect.height / nametagSprite.rect.width : 100f;
        var tag = MakeImage("Nametag", panel.transform, nametagSprite, new Color(0.85f, 0.40f, 0.35f));
        nametagRT = tag.rectTransform;
        Place(nametagRT, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(390f, 8f), new Vector2(tagW, tagH));
        nameText = MakeText("Name", tag.transform, font, 38, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, true);
        Stretch(nameText.rectTransform, 0.08f, 0.1f, 0.92f, 0.9f);

        // Metin
        Font activeBodyFont = bodyFont != null ? bodyFont : font;
        bodyText = MakeText("Body", panel.transform, activeBodyFont, bodyFontSize, bodyFontStyle, TextAnchor.UpperLeft, bodyTextColor, bodyOutline);
        if (bodyOutline)
        {
            var o = bodyText.GetComponent<Outline>();
            if (o != null) o.effectColor = bodyOutlineColor;
        }
        bodyRT = bodyText.rectTransform;
        Stretch(bodyRT, 0.24f, 0.12f, 0.95f, 0.78f);

        hintText = MakeText("Hint", panel.transform, font, 26, FontStyle.Normal, TextAnchor.LowerRight,
            new Color(BodyColor.r, BodyColor.g, BodyColor.b, 0.55f), false);
        Stretch(hintText.rectTransform, 0.60f, 0.03f, 0.96f, 0.16f);
        hintText.text = "dokun  ▼";

        // Başla / Devam / Bitir butonu (başta gizli)
        float btnW = 520f;
        float btnH = buttonSprite != null ? btnW * buttonSprite.rect.height / buttonSprite.rect.width : 160f;
        var btn = MakeImage("StartButton", root, buttonSprite, new Color(0.88f, 0.42f, 0.38f));
        startButton = btn.rectTransform;
        float btnY = dialogAtTop ? 110f : (40f + panelH + 40f);
        Place(startButton, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, btnY), new Vector2(btnW, btnH));
        var btnText = MakeText("Label", btn.transform, font, 52, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, true);
        Stretch(btnText.rectTransform, 0.05f, 0.15f, 0.95f, 0.95f);
        btnText.text = activeButtonText;
        btn.gameObject.SetActive(false);
    }

    // ---------- UI yardımcıları ----------

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static Image MakeImage(string name, Transform parent, Sprite sprite, Color fallback)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = sprite != null ? Color.white : fallback;
        img.preserveAspect = false;
        return img;
    }

    static Text MakeText(string name, Transform parent, Font font, int size, FontStyle style,
        TextAnchor anchor, Color color, bool outline)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font; t.fontSize = size; t.fontStyle = style;
        t.alignment = anchor; t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        if (outline)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = OutlineColor;
            o.effectDistance = new Vector2(2f, -2f);
        }
        return t;
    }

    static Sprite MakeCircleSprite(int size = 128)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size / 2f;
        var c = new Vector2(r - 0.5f, r - 0.5f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, Vector2.Distance(new Vector2(x, y), c) <= r - 1f ? Color.white : Color.clear);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}