using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using System.Windows.Input;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Data.Storage;

/// <summary>
/// 실행 폴더의 Data\Storage 아래 종류별 폴더에 JSON으로 저장한다.
/// <code>
/// Data\Storage\Mode\modes.json     모드 목록 + 현재 모드 (슬롯·실행/종료 매크로 포함)
/// Data\Storage\Hotkey\hotkey.json  Quick UI 단축키·팝업 위치
/// Data\Storage\Layout\layout.json  슬롯 배치
/// Data\Storage\Warning\warning.json 금지 프로그램 경고 주기
/// Data\Storage\Category\categories.json 프로그램 분류(분류마다 프로그램 목록)
/// Data\Storage\Slot\slots.json    저장된 슬롯 목록(다른 모드에서 골라 추가하는 슬롯)
/// Data\Storage\App\app.json        앱 공통 설정(트레이로 숨기기). 바꾸면 바로 저장한다
/// Data\Storage\Icon\{해시}.png     직접 삽입한 아이콘 이미지(줄인 것)
/// </code>
/// </summary>
public class JsonAppDataStorage : IAppDataStorage
{
    private const string ModeFolder = "Mode", HotkeyFolder = "Hotkey", LayoutFolder = "Layout", IconFolder = "Icon", WarningFolder = "Warning", CategoryFolder = "Category", SlotFolder = "Slot", AppFolder = "App";
    private const string ModeFileName = "modes.json", HotkeyFileName = "hotkey.json", LayoutFileName = "layout.json", WarningFileName = "warning.json",
        CategoryFileName = "categories.json", SlotFileName = "slots.json", AppFileName = "app.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        // 이름의 한글을 \uXXXX로 바꾸지 않고 그대로 쓴다.
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        // enum은 숫자 대신 이름으로 쓴다(예: "Grid", "Control, Alt").
        Converters = { new JsonStringEnumConverter() },
    };

    public JsonAppDataStorage()
        : this(Path.Combine(AppContext.BaseDirectory, "Data", "Storage"))
    {
    }

    public JsonAppDataStorage(string rootPath)
    {
        RootPath = rootPath;
    }

    public string RootPath { get; }

    private string PathOf(string folder, string file) => Path.Combine(RootPath, folder, file);

    // ── 읽기 ──────────────────────────────────

    public (List<ModeData> Modes, int CurrentIndex)? LoadModes()
    {
        var file = Read<ModesFile>(PathOf(ModeFolder, ModeFileName));
        if (file?.Modes is not { Count: > 0 } entries)
            return null;

        var modes = entries.Select(ToMode).ToList();
        return (modes, Math.Clamp(file.Current, 0, modes.Count - 1));
    }

    public AppSettingData LoadSettings() => new()
    {
        HideToTray = Read<AppFile>(PathOf(AppFolder, AppFileName))?.HideToTray ?? true,
        Hotkey = LoadHotkey() ?? new HotkeyData(),
        Layout = LoadLayout() ?? new QuickSlotLayoutData(),
        Warning = LoadWarning() ?? new WarningData(),
        Categories = LoadCategories() ?? new ProgramCategoryData(),
        SavedSlots = LoadSavedSlots(),
        WindowSizes = new JsonWindowSizeStorage(PathOf("Window", "window.json")).Load() ?? new WindowSizeData(),
    };

    public bool HasSavedSlots => File.Exists(PathOf(SlotFolder, SlotFileName));

    private SavedSlotData LoadSavedSlots()
    {
        // 실행 대상이 없거나 겹치는 슬롯은 건너뛴다.
        var data = new SavedSlotData();
        data.Slots.AddRange((Read<SlotsFile>(PathOf(SlotFolder, SlotFileName))?.Slots ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s.Link))
            .DistinctBy(s => s.Link, StringComparer.OrdinalIgnoreCase)
            .Select(ToSlot));
        return data;
    }

    private HotkeyData? LoadHotkey()
    {
        var file = Read<HotkeyFile>(PathOf(HotkeyFolder, HotkeyFileName));
        if (file == null)
            return null;

        var hotkey = new HotkeyData { PopupAtCursor = file.PopupAtCursor };
        if (file.Modifiers != ModifierKeys.None && file.Key != Key.None)
        {
            hotkey.Modifiers = file.Modifiers;
            hotkey.Key = file.Key;
        }
        return hotkey;
    }

    private QuickSlotLayoutData? LoadLayout()
    {
        var file = Read<LayoutFile>(PathOf(LayoutFolder, LayoutFileName));
        if (file == null)
            return null;

        // 범위를 벗어난 값은 QuickSlotLayoutData가 범위 안으로 맞춘다.
        return new QuickSlotLayoutData
        {
            Layout = file.Layout,
            ListCount = file.ListCount,
            GridColumns = file.GridColumns,
            GridRows = file.GridRows,
        };
    }

    private WarningData? LoadWarning()
    {
        var file = Read<WarningFile>(PathOf(WarningFolder, WarningFileName));
        return file == null ? null : new WarningData { RepeatMinutes = file.RepeatMinutes };
    }

    private ProgramCategoryData? LoadCategories()
    {
        var file = Read<CategoryFile>(PathOf(CategoryFolder, CategoryFileName));
        if (file == null)
            return null;

        // 이름이 비었거나 겹치는 분류, 분류 안에서 겹치는 프로그램은 건너뛴다.
        var data = new ProgramCategoryData();
        foreach (var entry in file.Categories ?? [])
        {
            var name = entry.Name?.Trim();
            if (string.IsNullOrEmpty(name) || data.Categories.Any(c => c.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase)))
                continue;

            var category = new CategoryData(name);
            category.Programs.AddRange(ToPrograms(entry.Programs)
                .DistinctBy(p => p.AppLink, StringComparer.OrdinalIgnoreCase));
            data.Categories.Add(category);
        }
        return data;
    }

    private static T? Read<T>(string path) where T : class
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException
                                      or NotSupportedException)
        {
            return null;
        }
    }

    private ModeData ToMode(ModeEntry entry)
    {
        var mode = new ModeData(string.IsNullOrWhiteSpace(entry.Name) ? "모드" : entry.Name);
        mode.StartMacros.AddRange((entry.StartMacros ?? []).Select(ToSlot));
        mode.Slots.AddRange((entry.Slots ?? []).Select(ToSlot));
        mode.EndPrograms.AddRange(ToPrograms(entry.EndPrograms));
        mode.BlockedPrograms.AddRange(ToPrograms(entry.BlockedPrograms));
        return mode;
    }

    private static IEnumerable<ProgramData> ToPrograms(List<ProgramEntry>? entries) =>
        (entries ?? [])
        .Where(p => !string.IsNullOrWhiteSpace(p.AppLink))
        .Select(p => new ProgramData(p.Name ?? p.AppLink!, p.AppLink!));

    private static List<ProgramEntry> ToEntries(List<ProgramData> programs) =>
        programs.Select(p => new ProgramEntry { Name = p.Name, AppLink = p.AppLink }).ToList();

    private QuickSlotData ToSlot(SlotEntry entry)
    {
        var slot = new QuickSlotData(entry.Name ?? "", entry.Link ?? "", entry.Description ?? "")
        {
            RunAsAdmin = entry.RunAsAdmin,
            WhenRunning = entry.WhenRunning,
        };

        switch (entry.IconSource)
        {
            case E_IconSource.FilePath when !string.IsNullOrEmpty(entry.IconPath):
                slot.Icon.SetPath(entry.IconPath);
                break;
            case E_IconSource.Embedded when ReadIcon(entry.IconFile) is { } bytes:
                slot.Icon.SetBytes(bytes);
                break;
        }
        return slot;
    }

    /// <summary>Icon 폴더의 이미지. 파일이 없어졌으면 null(아이콘 없음으로 읽는다).</summary>
    private byte[]? ReadIcon(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName) || fileName != Path.GetFileName(fileName))
            return null;

        try
        {
            var path = PathOf(IconFolder, fileName);
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // ── 쓰기 ──────────────────────────────────

    public bool Save(AppData data)
    {
        try
        {
            var files = ToFiles(data);
            Write(PathOf(ModeFolder, ModeFileName), JsonSerializer.Serialize(files.Modes, Options));
            Write(PathOf(HotkeyFolder, HotkeyFileName), JsonSerializer.Serialize(files.Hotkey, Options));
            Write(PathOf(LayoutFolder, LayoutFileName), JsonSerializer.Serialize(files.Layout, Options));
            Write(PathOf(WarningFolder, WarningFileName), JsonSerializer.Serialize(files.Warning, Options));
            Write(PathOf(CategoryFolder, CategoryFileName), JsonSerializer.Serialize(files.Categories, Options));
            Write(PathOf(SlotFolder, SlotFileName), JsonSerializer.Serialize(files.SavedSlots, Options));
            SaveIcons(data);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public bool SaveAppSetting(AppSettingData settings)
    {
        try
        {
            Write(PathOf(AppFolder, AppFileName),
                JsonSerializer.Serialize(new AppFile { HideToTray = settings.HideToTray }, Options));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public bool SaveCurrentMode(string name, int index)
    {
        var path = PathOf(ModeFolder, ModeFileName);
        var file = Read<ModesFile>(path);
        if (file?.Modes is not { Count: > 0 } modes)
            return false;

        var saved = index >= 0 && index < modes.Count && modes[index].Name == name
            ? index
            : modes.FindIndex(m => m.Name == name);
        if (saved < 0)
            return false;
        if (file.Current == saved)
            return true;

        try
        {
            file.Current = saved;
            Write(path, JsonSerializer.Serialize(file, Options));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public string Describe(AppData data)
    {
        var files = ToFiles(data);
        files.Modes.Current = 0; // 모드를 바꾸는 것은 설정 변경이 아니다.
        return JsonSerializer.Serialize(files.Modes, Options)
               + JsonSerializer.Serialize(files.Hotkey, Options)
               + JsonSerializer.Serialize(files.Layout, Options)
               + JsonSerializer.Serialize(files.Warning, Options)
               + JsonSerializer.Serialize(files.Categories, Options)
               + JsonSerializer.Serialize(files.SavedSlots, Options);
    }

    private static void Write(string path, string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
    }

    /// <summary>쓰는 아이콘 이미지를 Icon 폴더에 저장하고, 더 이상 쓰지 않는 이미지 파일은 지운다.</summary>
    private void SaveIcons(AppData data)
    {
        var folder = Path.Combine(RootPath, IconFolder);
        var used = AllSlots(data)
            .Where(s => s.Icon.Source == E_IconSource.Embedded && s.Icon.Bytes != null)
            .Select(s => IconImageFile.Get(s.Icon.Bytes!))
            .DistinctBy(i => i.FileName)
            .ToList();

        if (used.Count > 0)
            Directory.CreateDirectory(folder);
        foreach (var icon in used)
        {
            var path = Path.Combine(folder, icon.FileName);
            if (!File.Exists(path))
                File.WriteAllBytes(path, icon.Bytes);
        }

        if (!Directory.Exists(folder))
            return;
        var keep = used.Select(i => i.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var path in Directory.GetFiles(folder, "*.png"))
        {
            if (keep.Contains(Path.GetFileName(path)))
                continue;
            try
            {
                File.Delete(path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // 다른 프로그램이 열고 있으면 남겨 둔다. 다음 저장 때 다시 지운다.
            }
        }
    }

    private static IEnumerable<QuickSlotData> AllSlots(AppData data) =>
        data.Modes.SelectMany(m => m.StartMacros.Concat(m.Slots)).Concat(data.Settings.SavedSlots.Slots);

    private static (ModesFile Modes, HotkeyFile Hotkey, LayoutFile Layout, WarningFile Warning, CategoryFile Categories,
        SlotsFile SavedSlots)
        ToFiles(AppData data)
    {
        var settings = data.Settings;
        var modes = new ModesFile
        {
            Current = Math.Max(0, data.Modes.ToList().IndexOf(data.Current)),
            Modes = data.Modes.Select(m => new ModeEntry
            {
                Name = m.Name,
                StartMacros = m.StartMacros.Select(ToEntry).ToList(),
                Slots = m.Slots.Select(ToEntry).ToList(),
                EndPrograms = ToEntries(m.EndPrograms),
                BlockedPrograms = ToEntries(m.BlockedPrograms),
            }).ToList(),
        };
        var hotkey = new HotkeyFile
        {
            Modifiers = settings.Hotkey.Modifiers,
            Key = settings.Hotkey.Key,
            PopupAtCursor = settings.Hotkey.PopupAtCursor,
        };
        var layout = new LayoutFile
        {
            Layout = settings.Layout.Layout,
            ListCount = settings.Layout.ListCount,
            GridColumns = settings.Layout.GridColumns,
            GridRows = settings.Layout.GridRows,
        };
        var warning = new WarningFile { RepeatMinutes = settings.Warning.RepeatMinutes };
        var categories = new CategoryFile
        {
            Categories = settings.Categories.Categories
                .Select(c => new CategoryEntry { Name = c.Name, Programs = ToEntries(c.Programs) })
                .ToList(),
        };
        var savedSlots = new SlotsFile { Slots = settings.SavedSlots.Slots.Select(ToEntry).ToList() };
        return (modes, hotkey, layout, warning, categories, savedSlots);
    }

    private static SlotEntry ToEntry(QuickSlotData slot)
    {
        var icon = slot.Icon;
        return new SlotEntry
        {
            Name = slot.Name,
            Description = slot.Description,
            Link = slot.ShortcutLink,
            RunAsAdmin = slot.RunAsAdmin,
            WhenRunning = slot.WhenRunning,
            IconSource = icon.Source,
            IconPath = icon.Source == E_IconSource.FilePath ? icon.Path : null,
            IconFile = icon.Source == E_IconSource.Embedded && icon.Bytes != null
                ? IconImageFile.Get(icon.Bytes).FileName
                : null,
        };
    }

    // ── 파일 모양 ──────────────────────────────

    private class AppFile
    {
        /// <summary>파일에 없으면 기본값(true)으로 읽는다.</summary>
        public bool? HideToTray { get; set; }
    }

    private class ModesFile
    {
        /// <summary>현재 모드의 위치(Modes 안의 순서, 0부터).</summary>
        public int Current { get; set; }
        public List<ModeEntry>? Modes { get; set; }
    }

    private class ModeEntry
    {
        public string? Name { get; set; }
        public List<SlotEntry>? StartMacros { get; set; }
        public List<SlotEntry>? Slots { get; set; }
        public List<ProgramEntry>? EndPrograms { get; set; }
        public List<ProgramEntry>? BlockedPrograms { get; set; }
    }

    private class ProgramEntry
    {
        public string? Name { get; set; }
        public string? AppLink { get; set; }
    }

    private class WarningFile
    {
        public int RepeatMinutes { get; set; }
    }

    private class CategoryFile
    {
        /// <summary>분류(만든 순서).</summary>
        public List<CategoryEntry>? Categories { get; set; }
    }

    private class CategoryEntry
    {
        public string? Name { get; set; }
        public List<ProgramEntry>? Programs { get; set; }
    }

    private class SlotsFile
    {
        /// <summary>저장된 슬롯(등록한 순서).</summary>
        public List<SlotEntry>? Slots { get; set; }
    }

    private class SlotEntry
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Link { get; set; }
        public bool RunAsAdmin { get; set; }
        public E_RunningAction WhenRunning { get; set; }
        public E_IconSource IconSource { get; set; }

        /// <summary>IconSource가 FilePath일 때의 이미지 경로.</summary>
        public string? IconPath { get; set; }

        /// <summary>IconSource가 Embedded일 때 Icon 폴더 안의 이미지 파일 이름.</summary>
        public string? IconFile { get; set; }
    }

    private class HotkeyFile
    {
        public ModifierKeys Modifiers { get; set; }
        public Key Key { get; set; }
        public bool PopupAtCursor { get; set; }
    }

    private class LayoutFile
    {
        public E_SlotLayout Layout { get; set; }
        public int ListCount { get; set; }
        public int GridColumns { get; set; }
        public int GridRows { get; set; }
    }
}
