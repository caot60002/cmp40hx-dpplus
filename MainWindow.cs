using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed class MainWindow : Form
{
    private readonly Label profile;
    private readonly Label rgb;
    private readonly Button enable;
    private readonly Button restore;
    private readonly Button limited;
    private readonly Button full;

    public MainWindow()
    {
        Text = "CMP 40HX DP++  •  v" + typeof(MainWindow).Assembly.GetName().Version.ToString(3);
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        ClientSize = new Size(556, 455);
        BackColor = Color.White;
        ForeColor = Color.FromArgb(25, 41, 54);

        AddLabel("ASUS CMP 40HX  •  J1 DisplayPort", 18, 30, true);
        AddLabel("Cần V19 của Cyridd 3.2.0 hoặc 3.2.1 cho ID 1F0B hoặc 1F07.", 51, 28);
        profile = AddLabel("", 82, 48);
        enable = AddButton("Bật DP++", 22, 137, () => ChangeProfile(true));
        restore = AddButton("Khôi phục V19", 284, 137, () => ChangeProfile(false));
        AddLabel("Sau khi đổi V19, tắt hẳn máy và bật lại qua 40HX Unlock.", 182, 35);

        AddLabel("Dải RGB của màn hình chính", 230, 28, true);
        rgb = AddLabel("", 261, 48);
        limited = AddButton("Limited 16–235", 22, 315, () => ChangeRange(RgbRange.Limited));
        full = AddButton("Full 0–255", 284, 315, () => ChangeRange(RgbRange.Full));
        AddLabel("Chọn dải màu theo bảng kiểm tra đi kèm. Màn hình có thể chớp.", 360, 32);
        AddButton("Xem chẩn đoán Cyridd", 22, 397, ShowCyriddReport).Enabled = true;
        Shown += (s, e) => RefreshState();
    }

    private Label AddLabel(string text, int y, int height, bool heading = false)
    {
        var label = new Label
        {
            Text = text,
            Bounds = new Rectangle(22, y, 512, height),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = heading ? new Font(Font.FontFamily, 12, FontStyle.Bold) : Font
        };
        Controls.Add(label);
        return label;
    }

    private Button AddButton(string text, int x, int y, Action action)
    {
        var button = new Button
        {
            Text = text,
            Bounds = new Rectangle(x, y, 250, 40),
            Enabled = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(241, 246, 248)
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(183, 201, 210);
        button.Click += (s, e) => RunAction(action);
        Controls.Add(button);
        return button;
    }

    private void RefreshState()
    {
        try
        {
            var state = DPPlus.Inspect();
            profile.Text = state.Location + "  •  " + state.Profile;
            enable.Enabled = state.Profile == One.V19;
            restore.Enabled = !enable.Enabled;
        }
        catch (Exception ex)
        {
            profile.Text = ex.Message;
            enable.Enabled = restore.Enabled = false;
        }
        try
        {
            using var output = new RgbRange();
            bool isFull = output.Read() == RgbRange.Full;
            rgb.Text = "RGB 8-bit  •  " + (isFull ? "Full 0–255" : "Limited 16–235");
            limited.Enabled = isFull;
            full.Enabled = !isFull;
        }
        catch (Exception ex)
        {
            rgb.Text = ex.Message;
            limited.Enabled = full.Enabled = false;
        }
    }

    private void RunAction(Action action)
    {
        try
        {
            UseWaitCursor = true;
            action();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            RefreshState();
            UseWaitCursor = false;
        }
    }

    private void ChangeProfile(bool apply)
    {
        string confirm = apply
            ? "Bật DP++ cho cáp DP sang HDMI thụ động ở cổng J1? Giữ GPU dự phòng để khôi phục nếu mất hình."
            : "Trả về V19 gốc của Cyridd? Cáp DP sang HDMI thụ động có thể mất tín hiệu.";
        if (MessageBox.Show(this, confirm, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;
        DPPlus.Apply(apply);
        MessageBox.Show(this, "Đã lưu cấu hình. Tắt hẳn máy rồi bật lại qua 40HX Unlock.", Text);
    }

    private void ChangeRange(byte range)
    {
        using var output = new RgbRange();
        output.Apply(range);
    }

    private void ShowCyriddReport()
    {
        RefreshState();
        using var dialog = new Form
        {
            Text = "Chẩn đoán Cyridd",
            ClientSize = new Size(730, 485),
            MinimumSize = new Size(460, 300),
            StartPosition = FormStartPosition.CenterParent,
            ShowInTaskbar = false,
            Font = Font
        };
        var summary = new Label
        {
            Text = "Trạng thái hiện tại\r\n" + profile.Text + "\r\n" + rgb.Text
                + "\r\n\r\nBáo cáo đã lưu của Cyridd có thể thuộc lần khởi động trước.",
            Dock = DockStyle.Top,
            Height = 125,
            Padding = new Padding(12, 8, 12, 8)
        };
        var report = new TextBox
        {
            Text = CyriddReport.ReadLatest(),
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            Font = new Font(FontFamily.GenericMonospace, 10)
        };
        dialog.Controls.Add(report);
        dialog.Controls.Add(summary);
        dialog.ShowDialog(this);
    }
}
