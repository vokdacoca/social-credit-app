using System.Collections.Generic;

// Order of the columns: English (default), French, Russian, German.
public static class Lang
{
    public static int Current = 0;
    public static readonly string[] Codes = { "en", "fr", "ru", "de" };
    public static readonly string[] Names = { "English", "Français", "Русский", "Deutsch" };

    static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>();

    static void A(string key, string en, string fr, string ru, string de) { T[key] = new[] { en, fr, ru, de }; }

    public static string S(string key)
    {
        string[] v;
        return T.TryGetValue(key, out v) ? v[Current] : key;
    }

    static Lang()
    {
        A("accounts", "Accounts", "Comptes", "Аккаунты", "Konten");
        A("settings", "Settings", "Réglages", "Настройки", "Optionen");
        A("picture", "Photo", "Photo", "Фото", "Foto");
        A("name", "Name", "Nom", "Имя", "Name");
        A("th", "TH", "HDV", "Ратуша", "RH");
        A("trophies", "Trophies", "Trophées", "Кубки", "Trophäen");
        A("tag", "Player tag", "Tag joueur", "Тег игрока", "Spieler-Tag");
        A("client", "Client", "Client", "Клиент", "Client");
        A("add", "+ Add", "+ Ajouter", "+ Добавить", "+ Neu");
        A("edit", "Edit", "Modifier", "Изменить", "Ändern");
        A("delete", "Delete", "Supprimer", "Удалить", "Löschen");
        A("refresh", "Refresh stats", "Actualiser", "Обновить", "Aktualisieren");
        A("selall", "Select all / none", "Tout / rien", "Все / ничего", "Alle / keine");
        A("launchsel", "Launch selected", "Lancer la sélection", "Запустить выбранные", "Auswahl starten");
        A("launchall", "Launch all", "Tout ouvrir", "Открыть все", "Alle starten");
        A("optimize", "Optimize clients", "Optimiser", "Оптимизировать", "Optimieren");
        A("empty", "No account yet. Click \"+ Add\".", "Aucun compte. Clique sur « + Ajouter ».", "Нет аккаунтов. Нажмите «+ Добавить».", "Noch kein Konto. Klicke „+ Neu“.");
        A("tags_help", "Player tags, one per line (#ABC123). Several lines = several accounts at once.",
                       "Tags joueur, un par ligne (#ABC123). Plusieurs lignes = plusieurs comptes d'un coup.",
                       "Теги игроков, по одному в строке (#ABC123). Несколько строк — несколько аккаунтов.",
                       "Spieler-Tags, einer pro Zeile (#ABC123). Mehrere Zeilen = mehrere Konten auf einmal.");
        A("manual_help", "Without an API key, or for a single account:", "Sans clé API, ou pour un seul compte :", "Без ключа API или для одного аккаунта:", "Ohne API-Schlüssel oder für ein Konto:");
        A("client_help", "Client ID (emulator instance name or number)", "ID du client (nom ou numéro d'instance)", "ID клиента (имя или номер инстанса)", "Client-ID (Instanzname oder -nummer)");
        A("ok", "OK", "OK", "ОК", "OK");
        A("cancel", "Cancel", "Annuler", "Отмена", "Abbrechen");
        A("confirm_delete", "Delete the checked accounts?", "Supprimer les comptes cochés ?", "Удалить отмеченные аккаунты?", "Markierte Konten löschen?");
        A("none_checked", "Check at least one account.", "Coche au moins un compte.", "Отметьте хотя бы один аккаунт.", "Markiere mindestens ein Konto.");
        A("one_checked", "Check exactly one account (or double-click it).", "Coche un seul compte (ou double-clique dessus).", "Отметьте один аккаунт (или двойной щелчок).", "Markiere genau ein Konto (oder Doppelklick).");
        A("added", "{0} account(s) added", "{0} compte(s) ajouté(s)", "Добавлено: {0}", "{0} Konto(en) hinzugefügt");
        A("skipped", "{0} already there", "{0} déjà présent(s)", "уже есть: {0}", "{0} schon vorhanden");
        A("loading", "Fetching from Clash of Clans…", "Récupération depuis Clash of Clans…", "Загрузка из Clash of Clans…", "Lade aus Clash of Clans…");
        A("updated", "{0} account(s) updated", "{0} compte(s) actualisé(s)", "Обновлено: {0}", "{0} Konto(en) aktualisiert");
        A("api_error", "Could not fetch {0}: {1}", "Impossible de récupérer {0} : {1}", "Не удалось получить {0}: {1}", "{0} nicht abrufbar: {1}");
        A("no_key", "Add your API key in Settings first.", "Ajoute d'abord ta clé API dans Réglages.", "Сначала добавьте ключ API в настройках.", "Trage zuerst deinen API-Schlüssel ein.");
        A("no_client", "No client program set. Choose one in Settings.", "Aucun programme client. Choisis-en un dans Réglages.", "Клиент не задан. Выберите его в настройках.", "Kein Client-Programm. Wähle eins in den Optionen.");
        A("no_id", "No client ID for: {0}", "Pas d'ID client pour : {0}", "Нет ID клиента для: {0}", "Keine Client-ID für: {0}");
        A("launching", "Opening client {0}/{1}…", "Ouverture du client {0}/{1}…", "Открытие клиента {0}/{1}…", "Starte Client {0}/{1}…");
        A("launched", "{0} client(s) started", "{0} client(s) lancé(s)", "Запущено клиентов: {0}", "{0} Client(s) gestartet");
        A("launch_fail", "Could not start: {0}", "Impossible de lancer : {0}", "Не удалось запустить: {0}", "Start fehlgeschlagen: {0}");
        A("optimized", "{0} client process(es) optimized, {1} MB freed", "{0} processus optimisé(s), {1} Mo libérés", "Оптимизировано процессов: {0}, освобождено {1} МБ", "{0} Prozess(e) optimiert, {1} MB frei");
        A("opt_none", "No client is running.", "Aucun client n'est ouvert.", "Нет запущенных клиентов.", "Kein Client läuft.");
        A("program", "Client program", "Programme client", "Программа клиента", "Client-Programm");
        A("args", "Arguments ({id} = client ID)", "Arguments ({id} = ID client)", "Аргументы ({id} = ID клиента)", "Argumente ({id} = Client-ID)");
        A("delay", "Seconds between two clients", "Secondes entre deux clients", "Секунд между клиентами", "Sekunden zwischen Clients");
        A("apikey", "Clash of Clans API key", "Clé API Clash of Clans", "Ключ API Clash of Clans", "Clash-of-Clans-API-Schlüssel");
        A("apiurl", "API server", "Serveur API", "Сервер API", "API-Server");
        A("apihelp", "Free key: developer.clashofclans.com, allowed IP 45.79.218.79 (RoyaleAPI proxy, which will see the key).",
                     "Clé gratuite : developer.clashofclans.com, IP autorisée 45.79.218.79 (proxy RoyaleAPI, qui verra la clé).",
                     "Бесплатный ключ: developer.clashofclans.com, IP 45.79.218.79 (прокси RoyaleAPI увидит ключ).",
                     "Gratis-Schlüssel: developer.clashofclans.com, IP 45.79.218.79 (Proxy RoyaleAPI sieht ihn).");
        A("source", "Update source (folder or https)", "Source des mises à jour (dossier ou https)", "Источник обновлений (папка или https)", "Update-Quelle (Ordner oder https)");
        A("detect", "Detect client", "Détecter le client", "Найти клиент", "Client suchen");
        A("detected", "Found: {0}", "Trouvé : {0}", "Найдено: {0}", "Gefunden: {0}");
        A("not_detected", "No emulator found (BlueStacks, LDPlayer, MuMu, Google Play Games).", "Aucun émulateur trouvé (BlueStacks, LDPlayer, MuMu, Google Play Games).", "Эмулятор не найден (BlueStacks, LDPlayer, MuMu, Google Play Games).", "Kein Emulator gefunden (BlueStacks, LDPlayer, MuMu, Google Play Games).");
        A("import", "Import instances", "Importer les instances", "Импорт инстансов", "Instanzen importieren");
        A("check", "Check for updates", "Chercher une mise à jour", "Проверить обновления", "Updates suchen");
        A("uptodate", "You have the latest version.", "Tu as la dernière version.", "У вас последняя версия.", "Du hast die neueste Version.");
        A("newver", "Version {0} is available. Install it now?", "La version {0} est disponible. L'installer ?", "Доступна версия {0}. Установить?", "Version {0} ist verfügbar. Jetzt installieren?");
        A("up_fail", "Update failed: {0}", "Mise à jour impossible : {0}", "Ошибка обновления: {0}", "Update fehlgeschlagen: {0}");
        A("no_source", "No update source set.", "Aucune source de mise à jour.", "Источник обновлений не задан.", "Keine Update-Quelle gesetzt.");
        A("install", "Install on this PC", "Installer sur ce PC", "Установить на ПК", "Auf PC installieren");
        A("installed", "Installed. A shortcut is on your desktop.", "Installée. Un raccourci est sur ton bureau.", "Установлено. Ярлык на рабочем столе.", "Installiert. Verknüpfung liegt auf dem Desktop.");
        A("save_fail", "Could not save: {0}", "Sauvegarde impossible : {0}", "Не удалось сохранить: {0}", "Speichern fehlgeschlagen: {0}");
    }
}
