using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MediaColor = System.Windows.Media.Color;

namespace TaskSetter.Visual.Tray;

/// <summary>
/// 작업 표시줄 오른쪽 알림 영역(숨겨진 아이콘)의 TaskSetter 아이콘.
/// 아이콘을 누르면 설정 창을 열고, 우클릭 메뉴에서 설정 열기·종료를 고른다.
/// 트레이로 숨기기가 켜져 있으면 설정 창을 X로 닫아도 앱은 꺼지지 않고 이 아이콘으로 남는다. "종료"는 늘 앱을 끈다.
/// </summary>
public sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _icon;
    private Icon? _image;
    private bool _hintShown;

    /// <summary>지금 뜬 풍선을 눌렀을 때 할 일. 없으면 null.</summary>
    private Action? _balloonClick;

    private readonly Action _open;

    /// <param name="open">설정 창을 연다.</param>
    /// <param name="exit">앱을 끈다.</param>
    public TrayIcon(Action open, Action exit, MediaColor color)
    {
        _open = open;
        var menu = new ContextMenuStrip();
        var openItem = new ToolStripMenuItem("설정 열기", null, (_, _) => open());
        openItem.Font = new Font(openItem.Font, System.Drawing.FontStyle.Bold); // 아이콘을 눌렀을 때 하는 일
        menu.Items.Add(openItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("종료", null, (_, _) => exit()));

        _icon = new NotifyIcon { Text = "TaskSetter", ContextMenuStrip = menu };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                open();
        };
        _icon.BalloonTipClicked += (_, _) => _balloonClick?.Invoke();
        SetColor(color);
        _icon.Visible = true;
    }

    /// <summary>아이콘 색을 테마 네온 색에 맞춘다.</summary>
    public void SetColor(MediaColor color)
    {
        var old = _image;
        _image = Draw(Color.FromArgb(color.R, color.G, color.B));
        _icon.Icon = _image;
        old?.Dispose();
    }

    /// <summary>창을 숨길 때 한 번만 "트레이에서 계속 실행 중" 알림을 띄운다.</summary>
    public void ShowHiddenHintOnce()
    {
        if (_hintShown)
            return;
        _hintShown = true;
        _balloonClick = null;
        _icon.ShowBalloonTip(3000, "TaskSetter",
            "창을 닫아도 여기에서 계속 실행됩니다. 끄려면 아이콘을 우클릭해 '종료'를 누르세요.", ToolTipIcon.Info);
    }

    /// <summary>새 버전이 나왔다고 알린다. 풍선을 누르면 설정 창을 연다.</summary>
    public void ShowUpdate(string message)
    {
        _balloonClick = _open;
        _icon.ShowBalloonTip(5000, "TaskSetter 업데이트", message, ToolTipIcon.Info);
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
        _image?.Dispose();
    }

    /// <summary>어두운 바탕에 네온 테두리와 "T"를 그린 32×32 아이콘.</summary>
    private static Icon Draw(Color neon)
    {
        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);
            using var background = new SolidBrush(Color.FromArgb(255, 3, 8, 10));
            g.FillRectangle(background, 1, 1, 30, 30);
            using var border = new Pen(neon, 2);
            g.DrawRectangle(border, 2, 2, 27, 27);
            using var font = new Font("Consolas", 19, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel);
            using var text = new SolidBrush(neon);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("T", font, text, new RectangleF(0, 1, 32, 32), format);
        }

        var handle = bitmap.GetHicon();
        try
        {
            using var temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
}
