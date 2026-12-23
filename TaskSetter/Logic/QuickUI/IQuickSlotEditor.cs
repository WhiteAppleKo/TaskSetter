using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// 유저가 UI로 슬롯 하나를 새로 만들거나 고치는 과정.
/// <para>
/// 흐름: BeginCreate / BeginEdit → Set·Pick 으로 Draft 수정 → Commit(저장) 또는 Cancel(취소).
/// 편집 중에는 원본이 아니라 복사본(Draft)만 바뀌므로, 취소하면 원본은 그대로 남는다.
/// </para>
/// </summary>
public interface IQuickSlotEditor
{
    /// <summary>편집 중인 복사본. 편집 중이 아니면 null. UI는 이 값을 화면에 보여 준다.</summary>
    QuickSlotData? Draft { get; }

    /// <summary>편집 중인지.</summary>
    bool IsEditing { get; }

    /// <summary>새 슬롯을 만드는 중이면 true, 기존 슬롯을 고치는 중이면 false.</summary>
    bool IsNew { get; }

    /// <summary>Draft가 바뀔 때마다 발생한다. UI는 이걸 받아 화면을 갱신한다.</summary>
    event Action<QuickSlotData>? DraftChanged;

    /// <summary>빈 슬롯으로 새로 만들기를 시작한다.</summary>
    void BeginCreate();

    /// <summary>기존 슬롯 고치기를 시작한다. 원본은 Commit 전까지 바뀌지 않는다.</summary>
    void BeginEdit(QuickSlotData slot);

    void SetName(string name);
    void SetDescription(string description);

    /// <summary>실행 대상을 직접 입력한다(URL 등).</summary>
    void SetShortcutLink(string link);

    /// <summary>지금 실행 대상을 관리자 권한으로 실행할 수 있는지. 문서·폴더·URL이면 false.</summary>
    bool CanRunAsAdmin { get; }

    /// <summary>관리자 권한으로 실행할지 정한다. 지원하지 않는 대상이면 저장할 때 꺼진다.</summary>
    void SetRunAsAdmin(bool runAsAdmin);

    /// <summary>관리자 권한으로 실행할 때 그 프로그램이 이미 켜져 있으면 어떻게 할지 정한다.</summary>
    void SetWhenRunning(E_RunningAction action);

    /// <summary>
    /// 설치된 앱 목록에서 실행할 프로그램을 고른다. 이름이 비어 있으면 앱 이름으로 채운다.
    /// 실행 대상은 shell:AppsFolder\{앱ID} 형식으로 저장되어 설치 경로가 바뀌어도 열린다.
    /// </summary>
    /// <returns>골랐으면 true, 취소하면 false.</returns>
    bool PickInstalledApp();

    /// <summary>파일 선택 창으로 실행할 파일(문서·스크립트 등)을 고른다. 이름이 비어 있으면 파일 이름으로 채운다.</summary>
    /// <returns>골랐으면 true, 취소하면 false.</returns>
    bool PickShortcutFile();

    /// <summary>폴더 선택 창으로 열 폴더를 고른다. 이름이 비어 있으면 폴더 이름으로 채운다.</summary>
    /// <returns>골랐으면 true, 취소하면 false.</returns>
    bool PickShortcutFolder();

    /// <summary>
    /// 이미지 선택 창으로 아이콘을 고른다.
    /// FilePath면 경로만 저장하고, Embedded면 이미지 데이터를 직접 넣는다. None이면 아이콘을 지운다.
    /// </summary>
    /// <returns>아이콘을 바꿨으면 true, 취소했거나 파일을 읽지 못했으면 false.</returns>
    bool PickIcon(E_IconSource source);

    void ClearIcon();

    /// <returns>저장할 수 없는 이유 목록. 비어 있으면 저장 가능.</returns>
    IReadOnlyList<string> Validate();

    /// <summary>
    /// 편집 내용을 저장하고 편집을 끝낸다. 기존 슬롯이면 원본에 반영하고, 새 슬롯이면 새 객체를 돌려준다.
    /// </summary>
    /// <returns>저장된 슬롯. Validate에 걸리면 저장하지 않고 null(편집은 계속된다).</returns>
    QuickSlotData? Commit();

    /// <summary>편집 내용을 버리고 편집을 끝낸다.</summary>
    void Cancel();
}
