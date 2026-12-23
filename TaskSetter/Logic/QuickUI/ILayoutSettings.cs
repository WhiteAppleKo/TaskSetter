using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// Quick UI 슬롯 배치 설정(QuickSlotLayoutData)을 바꾼다. 모든 모드에 공통인 설정 하나를 다룬다.
/// 범위를 벗어난 값은 범위 안으로 맞춰진다.
/// </summary>
public interface ILayoutSettings
{
    /// <summary>현재 배치 설정. 화면은 이 값을 읽어 그린다.</summary>
    QuickSlotLayoutData Layout { get; }

    /// <summary>리스트 형태인지 격자 형태인지 바꾼다.</summary>
    void SetLayout(E_SlotLayout layout);

    /// <summary>리스트 형태에서 한 화면에 표시할 줄 수를 바꾼다.</summary>
    void SetListCount(int count);

    /// <summary>격자 형태의 가로(N)·세로(M) 칸 수를 바꾼다.</summary>
    void SetGridSize(int columns, int rows);
}
