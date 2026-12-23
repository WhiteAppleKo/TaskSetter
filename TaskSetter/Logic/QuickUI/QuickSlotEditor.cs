using System.IO;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// IQuickSlotEditor 구현. 원본 대신 복사본(Draft)을 고치고, Commit 때만 원본에 반영한다.
/// 파일·폴더·이미지 선택 창은 IFileSelector에 맡긴다.
/// </summary>
public class QuickSlotEditor : IQuickSlotEditor
{
    private readonly IFileSelector _fileSelector;

    /// <summary>고치는 중인 원본. 새로 만드는 중이면 null.</summary>
    private QuickSlotData? _original;

    public QuickSlotData? Draft { get; private set; }
    public bool IsEditing => Draft != null;
    public bool IsNew => IsEditing && _original == null;

    public event Action<QuickSlotData>? DraftChanged;

    public QuickSlotEditor(IFileSelector fileSelector)
    {
        _fileSelector = fileSelector;
    }

    // ── 편집 시작 ──────────────────────────────

    public void BeginCreate()
    {
        _original = null;
        Draft = new QuickSlotData("", "");
        NotifyChanged();
    }

    public void BeginEdit(QuickSlotData slot)
    {
        _original = slot;
        Draft = new QuickSlotData("", "");
        CopyInto(slot, Draft);
        NotifyChanged();
    }

    // ── 값 설정 ────────────────────────────────

    public void SetName(string name)
    {
        RequireDraft().Name = name;
        NotifyChanged();
    }

    public void SetDescription(string description)
    {
        RequireDraft().Description = description;
        NotifyChanged();
    }

    public void SetShortcutLink(string link)
    {
        RequireDraft().ShortcutLink = link;
        NotifyChanged();
    }

    public bool CanRunAsAdmin => Draft != null && ShortcutMacro.CanRunAsAdmin(Draft.ShortcutLink);

    public void SetRunAsAdmin(bool runAsAdmin)
    {
        RequireDraft().RunAsAdmin = runAsAdmin;
        NotifyChanged();
    }

    public void SetWhenRunning(E_RunningAction action)
    {
        RequireDraft().WhenRunning = action;
        NotifyChanged();
    }

    public bool PickInstalledApp()
    {
        var draft = RequireDraft();
        var app = _fileSelector.SelectInstalledApp();
        if (app == null)
            return false;

        draft.ShortcutLink = app.LaunchLink;
        FillNameIfEmpty(draft, app.Name);
        NotifyChanged();
        return true;
    }

    public bool PickShortcutFile()
    {
        var draft = RequireDraft();
        var path = _fileSelector.SelectFile();
        if (path == null)
            return false;

        draft.ShortcutLink = path;
        FillNameIfEmpty(draft, Path.GetFileNameWithoutExtension(path));
        NotifyChanged();
        return true;
    }

    public bool PickShortcutFolder()
    {
        var draft = RequireDraft();
        var path = _fileSelector.SelectFolder();
        if (path == null)
            return false;

        draft.ShortcutLink = path;
        // "C:\" 같은 드라이브 루트는 폴더 이름이 없으므로 경로 자체를 이름으로 쓴다.
        var folderName = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        FillNameIfEmpty(draft, string.IsNullOrEmpty(folderName) ? path : folderName);
        NotifyChanged();
        return true;
    }

    public bool PickIcon(E_IconSource source)
    {
        var draft = RequireDraft();

        if (source == E_IconSource.None)
        {
            ClearIcon();
            return true;
        }

        var path = _fileSelector.SelectImageFile();
        if (path == null)
            return false;

        if (source == E_IconSource.FilePath)
        {
            draft.Icon.SetPath(path);
        }
        else
        {
            try
            {
                draft.Icon.SetBytes(File.ReadAllBytes(path));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        NotifyChanged();
        return true;
    }

    public void ClearIcon()
    {
        RequireDraft().Icon.Clear();
        NotifyChanged();
    }

    // ── 검사·저장·취소 ─────────────────────────

    public IReadOnlyList<string> Validate()
    {
        var draft = RequireDraft();
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(draft.Name))
            errors.Add("이름을 입력하세요.");
        if (string.IsNullOrWhiteSpace(draft.ShortcutLink))
            errors.Add("실행할 대상(파일·폴더·URL)을 지정하세요.");

        return errors;
    }

    public QuickSlotData? Commit()
    {
        var draft = RequireDraft();
        if (Validate().Count > 0)
            return null;

        draft.Name = draft.Name.Trim();
        draft.ShortcutLink = draft.ShortcutLink.Trim();
        draft.RunAsAdmin = draft.RunAsAdmin && CanRunAsAdmin;

        QuickSlotData result;
        if (_original != null)
        {
            CopyInto(draft, _original);
            result = _original;
        }
        else
        {
            result = draft;
        }

        EndEdit();
        return result;
    }

    public void Cancel()
    {
        EndEdit();
    }

    // ── 내부 ──────────────────────────────────

    private QuickSlotData RequireDraft()
    {
        return Draft ?? throw new InvalidOperationException(
            "편집 중이 아닙니다. BeginCreate 또는 BeginEdit를 먼저 호출하세요.");
    }

    private void EndEdit()
    {
        Draft = null;
        _original = null;
    }

    private void NotifyChanged()
    {
        if (Draft != null)
            DraftChanged?.Invoke(Draft);
    }

    private static void FillNameIfEmpty(QuickSlotData slot, string name)
    {
        if (string.IsNullOrWhiteSpace(slot.Name))
            slot.Name = name;
    }

    /// <summary>슬롯 내용(이름·설명·실행 대상·관리자 권한·아이콘)을 from에서 to로 복사한다.</summary>
    private static void CopyInto(QuickSlotData from, QuickSlotData to)
    {
        to.Name = from.Name;
        to.Description = from.Description;
        to.ShortcutLink = from.ShortcutLink;
        to.RunAsAdmin = from.RunAsAdmin;
        to.WhenRunning = from.WhenRunning;

        switch (from.Icon.Source)
        {
            case E_IconSource.FilePath:
                to.Icon.SetPath(from.Icon.Path);
                break;
            case E_IconSource.Embedded when from.Icon.Bytes != null:
                to.Icon.SetBytes(from.Icon.Bytes);
                break;
            default:
                to.Icon.Clear();
                break;
        }
    }
}
