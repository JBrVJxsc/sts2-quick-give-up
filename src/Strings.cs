using System.Collections.Generic;
using MegaCrit.Sts2.Core.Localization;

namespace QuickGiveUp;

/// <summary>
/// The mod's own UI text, keyed by the game's three-letter language codes (LocManager._supportedLanguages). The
/// button builds on the game's own PAUSE_MENU.GIVE_UP wording in each language. Kept out of the game's LocTables
/// because LocManager rebuilds them from disk on every language change.
/// </summary>
internal static class Strings
{
    public const string ButtonKey = "button";
    public const string HeaderKey = "header";
    public const string BodyKey = "body";

    private const string Fallback = "eng";

    private static readonly Dictionary<string, Dictionary<string, string>> Table = new()
    {
        ["eng"] = new()
        {
            [ButtonKey] = "Quick Give Up",
            [HeaderKey] = "Give up this run?",
            [BodyKey] = "Return to the main menu now.\nThis run will be deleted and won't appear in your run history.",
        },
        ["zhs"] = new()
        {
            [ButtonKey] = "快速放弃",
            [HeaderKey] = "要放弃本局吗？",
            [BodyKey] = "立即返回主菜单。\n本局将被删除，也不会出现在历史记录中。",
        },
        ["zht"] = new()
        {
            [ButtonKey] = "快速放棄",
            [HeaderKey] = "要放棄本局嗎？",
            [BodyKey] = "立即返回主選單。\n本局將被刪除，也不會出現在歷史紀錄中。",
        },
        ["jpn"] = new()
        {
            [ButtonKey] = "すぐにあきらめる",
            [HeaderKey] = "このプレイをあきらめますか？",
            [BodyKey] = "すぐにメインメニューに戻ります。\nこのプレイは削除され、プレイ履歴にも残りません。",
        },
        ["kor"] = new()
        {
            [ButtonKey] = "빠른 포기",
            [HeaderKey] = "이번 게임을 포기할까요?",
            [BodyKey] = "바로 메인 메뉴로 돌아갑니다.\n이번 게임은 삭제되며 기록에도 남지 않습니다.",
        },
        ["deu"] = new()
        {
            [ButtonKey] = "Schnell aufgeben",
            [HeaderKey] = "Diesen Run aufgeben?",
            [BodyKey] = "Sofort zum Hauptmenü zurückkehren.\nDieser Run wird gelöscht und erscheint nicht in deiner Run-Historie.",
        },
        ["fra"] = new()
        {
            [ButtonKey] = "Abandon rapide",
            [HeaderKey] = "Abandonner cette partie ?",
            [BodyKey] = "Revenir immédiatement au menu principal.\nCette partie sera supprimée et n'apparaîtra pas dans votre historique.",
        },
        ["esp"] = new()
        {
            [ButtonKey] = "Rendición rápida",
            [HeaderKey] = "¿Rendirse en esta partida?",
            [BodyKey] = "Vuelve al menú principal ahora mismo.\nEsta partida se eliminará y no aparecerá en tu historial.",
        },
        ["spa"] = new()
        {
            [ButtonKey] = "Rendición rápida",
            [HeaderKey] = "¿Rendirse en esta partida?",
            [BodyKey] = "Vuelve al menú principal ahora mismo.\nEsta partida se eliminará y no aparecerá en tu historial.",
        },
        ["ptb"] = new()
        {
            [ButtonKey] = "Abandonar rápido",
            [HeaderKey] = "Abandonar esta partida?",
            [BodyKey] = "Voltar ao menu principal agora.\nEsta partida será excluída e não aparecerá no seu histórico.",
        },
        ["ita"] = new()
        {
            [ButtonKey] = "Resa rapida",
            [HeaderKey] = "Arrendersi in questa partita?",
            [BodyKey] = "Torna subito al menu principale.\nQuesta partita verrà eliminata e non comparirà nella cronologia.",
        },
        ["pol"] = new()
        {
            [ButtonKey] = "Szybkie poddanie",
            [HeaderKey] = "Poddać tę wyprawę?",
            [BodyKey] = "Natychmiast wróć do menu głównego.\nTa wyprawa zostanie usunięta i nie pojawi się w historii.",
        },
        ["rus"] = new()
        {
            [ButtonKey] = "Быстро сдаться",
            [HeaderKey] = "Сдаться в этой игре?",
            [BodyKey] = "Сразу вернуться в главное меню.\nЭта игра будет удалена и не появится в истории.",
        },
        ["tur"] = new()
        {
            [ButtonKey] = "Hızlı Pes Et",
            [HeaderKey] = "Bu oyundan pes edilsin mi?",
            [BodyKey] = "Hemen ana menüye dön.\nBu oyun silinecek ve oyun geçmişinde görünmeyecek.",
        },
        ["ind"] = new()
        {
            [ButtonKey] = "Menyerah Cepat",
            [HeaderKey] = "Menyerah di permainan ini?",
            [BodyKey] = "Langsung kembali ke menu utama.\nPermainan ini akan dihapus dan tidak muncul di riwayat.",
        },
        ["tha"] = new()
        {
            [ButtonKey] = "ยอมแพ้ทันที",
            [HeaderKey] = "ยอมแพ้การเดินทางนี้หรือไม่?",
            [BodyKey] = "กลับไปที่เมนูหลักทันที\nการเดินทางนี้จะถูกลบและจะไม่แสดงในประวัติ",
        },
        ["ara"] = new()
        {
            [ButtonKey] = "استسلام سريع",
            [HeaderKey] = "الاستسلام في هذه اللعبة؟",
            [BodyKey] = "العودة إلى القائمة الرئيسية فورًا.\nسيتم حذف هذه اللعبة ولن تظهر في السجل.",
        },
    };

    public static IEnumerable<string> Languages => Table.Keys;

    public static IEnumerable<string> KeysFor(string language) => Table[language].Keys;

    public static string Get(string key) => Get(LocManager.Instance?.Language ?? Fallback, key);

    public static string Get(string language, string key)
    {
        if (Table.TryGetValue(language, out var entries) && entries.TryGetValue(key, out var text))
        {
            return text;
        }
        return Table[Fallback][key];
    }
}
