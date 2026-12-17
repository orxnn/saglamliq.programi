using Microsoft.Data.SqlClient;
using System.Data;
using System.Drawing.Drawing2D;

namespace SaglamliqProqrami;

public class Form1 : Form
{
    // SQL Server (Visual Studio ilə gələn LocalDB). Öz serverinizdirsə bunu dəyişin:
    // məs: "Server=.\\SQLEXPRESS;Integrated Security=true;TrustServerCertificate=true;"
    const string MasterConn = "Server=(localdb)\\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true;";
    const string DbName = "SaglamliqDB";
    const string Conn = MasterConn + "Database=" + DbName + ";";

    record Akt(string Ad, string Aralik, string Ikon, TimeSpan Bas, TimeSpan Son, string Sutun, string Baslig);

    static TimeSpan T(int h, int m) => new TimeSpan(h, m, 0);

    readonly Akt[] aktlar =
    {
        new("Oyanma vaxtı",     "(06:00 - 06:30)", "⏰", T(6,0),   T(6,30),  "Oyanma",        "Oyanma vaxtı"),
        new("Səhər idmanı",     "(06:30 - 06:45)", "🏋", T(6,30),  T(6,45),  "SeherIdmani",   "Səhər idmanı"),
        new("Səhər yeməyi",     "(06:45 - 7:00)",  "🍴", T(6,45),  T(7,0),   "SeherYemeyi",   "Səhər yeməyi"),
        new("Açıq hava / Gəzinti","(07:00 - 07:30)","☀", T(7,0),   T(7,30),  "AciqHava",      "Açıq hava / Gəzinti"),
        new("Günorta yeməyi",   "(13:00 - 14:00)", "🍴", T(13,0),  T(14,0),  "GunortaYemeyi", "Günorta yeməyi"),
        new("Axşam idmanı",     "(17:30 - 18:30)", "🏋", T(17,30), T(18,30), "AxsamIdmani",   "Axşam idmanı"),
        new("Axşam yeməyi",     "(19:00 - 19:30)", "🍴", T(19,0),  T(19,30), "AxsamYemeyi",   "Axşam yeməyi"),
        new("Yatmaq vaxtı",     "(22:00 - 23:00)", "🛏", T(22,0),  T(23,0),  "Yatmaq",        "Yatmaq vaxtı"),
    };

    DateTimePicker dtpTarix;
    Label lblAzTarix;
    readonly DateTimePicker[] dtpVaxt = new DateTimePicker[8];
    readonly Label[] lblDurum = new Label[8];
    readonly Bar[] bars = new Bar[3];
    readonly Label[] lblFaiz = new Label[3];
    readonly Label[] lblGun = new Label[3];
    DataGridView grid;
    bool tarixDeyisir;

    static readonly string[] Gunler = { "Bazar", "Bazar ertəsi", "Çərşənbə axşamı", "Çərşənbə", "Cümə axşamı", "Cümə", "Şənbə" };
    static readonly string[] Aylar = { "yanvar", "fevral", "mart", "aprel", "may", "iyun", "iyul", "avqust", "sentyabr", "oktyabr", "noyabr", "dekabr" };

    static readonly Color Ana = ColorTranslator.FromHtml("#0F766E");
    static readonly Color Fon = ColorTranslator.FromHtml("#F1F5F9");
    static readonly Color Metn = ColorTranslator.FromHtml("#0F172A");
    static readonly Color Boz = ColorTranslator.FromHtml("#64748B");

    public Form1()
    {
        Text = "Gündəlik Sağlamlıq Proqramı";
        ClientSize = new Size(1120, 740);
        MinimumSize = new Size(1000, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Fon;
        Font = new Font("Segoe UI", 9.5f);

        UiQur();
        TarixYaz();

        try
        {
            DbHazirla();
            YenileHamisi();
        }
        catch (Exception ex)
        {
            MessageBox.Show("SQL Server bağlantı xətası:\n" + ex.Message +
                "\n\nForm1.cs faylındakı MasterConn sətrini öz serverinizə görə dəyişin.",
                "Xəta", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void TarixYaz()
    {
        var d = dtpTarix.Value;
        lblAzTarix.Text = $"{Gunler[(int)d.DayOfWeek]}, {d.Day} {Aylar[d.Month - 1]} {d.Year}";
    }

    // ------------------------------------------------------------ DİZAYN
    void UiQur()
    {
        // Sıra vacibdir: əvvəl Fill, sonra Left, ən axırda Top
        var sag = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 18, 18, 18) };
        var sol = new Panel { Dock = DockStyle.Left, Width = 410, BackColor = Color.White, Padding = new Padding(18, 12, 18, 18) };
        var header = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = Ana };
        Controls.Add(sag);
        Controls.Add(sol);
        Controls.Add(header);

        // ---------- Başlıq
        header.Controls.Add(new Label
        {
            Text = "💓", Font = new Font("Segoe UI Emoji", 24), ForeColor = Color.White,
            BackColor = ColorTranslator.FromHtml("#115E59"), TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(24, 18, 60, 60)
        });
        header.Controls.Add(new Label
        {
            Text = "Gündəlik Sağlamlıq Proqramı", Font = new Font("Segoe UI", 20, FontStyle.Bold),
            ForeColor = Color.White, AutoSize = true, Location = new Point(100, 12)
        });
        header.Controls.Add(new Label
        {
            Text = "Gündəlik icra faizi izləyiciləri", Font = new Font("Segoe UI", 11),
            ForeColor = ColorTranslator.FromHtml("#FDE68A"), AutoSize = true, Location = new Point(103, 56)
        });

        dtpTarix = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy",
            Font = new Font("Segoe UI", 12), Width = 150,
            Location = new Point(ClientSize.Width - 190, 16), Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        dtpTarix.ValueChanged += DtpTarix_ValueChanged;
        header.Controls.Add(dtpTarix);
        lblAzTarix = new Label
        {
            ForeColor = Color.White, Font = new Font("Segoe UI", 10), AutoSize = false,
            TextAlign = ContentAlignment.MiddleRight, Size = new Size(300, 24),
            Location = new Point(ClientSize.Width - 340, 54), Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        header.Controls.Add(lblAzTarix);

        // ---------- Sol panel: gündəlik qeydlər
        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = aktlar.Length };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 34));
        for (int i = 0; i < aktlar.Length; i++) tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / aktlar.Length));

        Color[] bad = new[] { "#F59E0B", "#EF4444", "#22C55E", "#0EA5E9", "#22C55E", "#EF4444", "#22C55E", "#6366F1" }
            .Select(ColorTranslator.FromHtml).ToArray();

        for (int i = 0; i < aktlar.Length; i++)
        {
            int k = i;
            tbl.Controls.Add(new Label
            {
                Text = aktlar[i].Ikon, Font = new Font("Segoe UI Emoji", 15), ForeColor = Color.White,
                BackColor = bad[i], TextAlign = ContentAlignment.MiddleCenter,
                Anchor = AnchorStyles.None, Size = new Size(44, 44)
            }, 0, i);

            var txt = new Panel { Dock = DockStyle.Fill, Margin = new Padding(6, 6, 0, 6) };
            txt.Controls.Add(new Label
            {
                Text = aktlar[i].Aralik, Dock = DockStyle.Fill, ForeColor = Boz,
                Font = new Font("Segoe UI", 9), TextAlign = ContentAlignment.TopLeft
            });
            txt.Controls.Add(new Label
            {
                Text = aktlar[i].Ad, Dock = DockStyle.Top, Height = 26, ForeColor = Metn,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), TextAlign = ContentAlignment.BottomLeft
            });
            tbl.Controls.Add(txt, 1, i);

            dtpVaxt[i] = new DateTimePicker
            {
                Format = DateTimePickerFormat.Time, ShowUpDown = true, Font = new Font("Segoe UI", 11),
                Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(0, 0, 6, 0)
            };
            dtpVaxt[i].ValueChanged += (s, e) => DurumYenile(k);
            tbl.Controls.Add(dtpVaxt[i], 2, i);

            lblDurum[i] = new Label
            {
                AutoSize = false, Size = new Size(30, 30), Anchor = AnchorStyles.None,
                TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 13, FontStyle.Bold)
            };
            tbl.Controls.Add(lblDurum[i], 3, i);
            DurumYenile(i);
        }

        var btn = new Button
        {
            Text = "💾  Yaddaşa əlavə et", Dock = DockStyle.Bottom, Height = 52,
            FlatStyle = FlatStyle.Flat, BackColor = ColorTranslator.FromHtml("#16A34A"), ForeColor = Color.White,
            Font = new Font("Segoe UI", 12, FontStyle.Bold), Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += BtnSave_Click;

        var solBasliq = new Label
        {
            Text = "Gündəlik qeydlər", Dock = DockStyle.Top, Height = 46, ForeColor = Metn,
            Font = new Font("Segoe UI", 16, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft
        };
        sol.Controls.Add(tbl);
        sol.Controls.Add(btn);
        sol.Controls.Add(solBasliq);

        // ---------- Sağ panel: 3 faiz kartı + tarixçə
        var tarixce = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16) };
        var bosluq = new Panel { Dock = DockStyle.Top, Height = 18 };
        var stat = new TableLayoutPanel { Dock = DockStyle.Top, Height = 206, ColumnCount = 3, RowCount = 1 };
        for (int i = 0; i < 3; i++) stat.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        sag.Controls.Add(tarixce);
        sag.Controls.Add(bosluq);
        sag.Controls.Add(stat);

        string[] adlar = { "Bu həftə", "Bu ay", "Bu il" };
        Color[] renk = new[] { "#2563EB", "#DC2626", "#16A34A" }.Select(ColorTranslator.FromHtml).ToArray();
        for (int i = 0; i < 3; i++)
        {
            var kart = new Panel
            {
                Dock = DockStyle.Fill, BackColor = Color.White,
                Margin = new Padding(i == 0 ? 0 : 9, 0, i == 2 ? 0 : 9, 0)
            };
            bars[i] = new Bar { Fill = renk[i], Dock = DockStyle.Top, Height = 16 };
            var tutucu = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 8, 20, 20) };
            tutucu.Controls.Add(bars[i]);
            lblFaiz[i] = new Label
            {
                Text = "0%", Dock = DockStyle.Top, Height = 66, ForeColor = renk[i],
                Font = new Font("Segoe UI", 30, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(16, 0, 0, 0)
            };
            lblGun[i] = new Label
            {
                Text = "0 gün qeyd olunub", Dock = DockStyle.Top, Height = 28, ForeColor = Boz,
                Font = new Font("Segoe UI", 10), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 0, 0)
            };
            var bsl = new Label
            {
                Text = adlar[i], Dock = DockStyle.Top, Height = 40, ForeColor = Metn,
                Font = new Font("Segoe UI", 13, FontStyle.Bold), TextAlign = ContentAlignment.BottomLeft,
                Padding = new Padding(16, 0, 0, 0)
            };
            var zolaq = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = renk[i] };
            kart.Controls.Add(tutucu);
            kart.Controls.Add(lblGun[i]);
            kart.Controls.Add(lblFaiz[i]);
            kart.Controls.Add(bsl);
            kart.Controls.Add(zolaq);
            stat.Controls.Add(kart, i, 0);
        }

        grid = new DataGridView
        {
            Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
            ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
            RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, EnableHeadersVisualStyles = false,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, GridColor = ColorTranslator.FromHtml("#E2E8F0"),
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 54, RowTemplate = { Height = 34 }
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Ana;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Ana;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        grid.DefaultCellStyle.ForeColor = Metn;
        grid.DefaultCellStyle.SelectionBackColor = ColorTranslator.FromHtml("#CCFBF1");
        grid.DefaultCellStyle.SelectionForeColor = Metn;
        grid.AlternatingRowsDefaultCellStyle.BackColor = ColorTranslator.FromHtml("#F8FAFC");
        grid.CellFormatting += Grid_CellFormatting;
        grid.AutoGenerateColumns = false;
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Tarix", DataPropertyName = "Tarix", HeaderText = "Tarix", DefaultCellStyle = { Format = "dd.MM.yyyy" } });
        foreach (var a in aktlar)
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = a.Sutun, DataPropertyName = a.Sutun, HeaderText = a.Baslig, DefaultCellStyle = { Format = @"hh\:mm" } });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Faiz", DataPropertyName = "Faiz", HeaderText = "%", FillWeight = 60, DefaultCellStyle = { Format = "0.#'%'" } });

        tarixce.Controls.Add(grid);
        tarixce.Controls.Add(new Label
        {
            Text = "Tarixçə və bazanın qeydləri (SQL Server)", Dock = DockStyle.Top, Height = 40, ForeColor = Metn,
            Font = new Font("Segoe UI", 13, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft
        });
    }

    // Vaxt aralığa uyğundursa ✔ yaşıl, əks halda ✖ qırmızı
    void DurumYenile(int i)
    {
        var t = dtpVaxt[i].Value.TimeOfDay;
        t = new TimeSpan(t.Hours, t.Minutes, 0);
        bool ok = t >= aktlar[i].Bas && t <= aktlar[i].Son;
        lblDurum[i].Text = ok ? "✔" : "✖";
        lblDurum[i].ForeColor = ok ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
    }

    void Grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || grid.Columns[e.ColumnIndex].Name != "Faiz" || e.Value == null || e.Value == DBNull.Value) return;
        decimal f = Convert.ToDecimal(e.Value);
        e.CellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        e.CellStyle.ForeColor = f >= 75 ? Color.FromArgb(22, 163, 74) : f >= 40 ? Color.FromArgb(217, 119, 6) : Color.FromArgb(220, 38, 38);
    }

    // ------------------------------------------------------------ TARİX YOXLAMASI
    void DtpTarix_ValueChanged(object sender, EventArgs e)
    {
        if (tarixDeyisir) return;
        if (dtpTarix.Value.Date > DateTime.Today)
        {
            MessageBox.Show("Gələcək tarixi yazmaq olmaz!\nYalnız bu günü və ya keçmiş tarixi seçə bilərsiniz.",
                "Tarix xətası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            tarixDeyisir = true;
            dtpTarix.Value = DateTime.Today;
            tarixDeyisir = false;
        }
        TarixYaz();
    }

    // ------------------------------------------------------------ SQL
    void DbHazirla()
    {
        using (var c = new SqlConnection(MasterConn))
        {
            c.Open();
            new SqlCommand($"IF DB_ID('{DbName}') IS NULL CREATE DATABASE [{DbName}]", c).ExecuteNonQuery();
        }
        using (var c = new SqlConnection(Conn))
        {
            c.Open();
            string cols = string.Join(",\n", aktlar.Select(a => $"{a.Sutun} TIME(0) NOT NULL"));
            string sql = $@"IF OBJECT_ID('dbo.Gundelik') IS NULL
CREATE TABLE dbo.Gundelik(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Tarix DATE NOT NULL UNIQUE,
    {cols},
    Faiz DECIMAL(5,1) NOT NULL)";
            new SqlCommand(sql, c).ExecuteNonQuery();
            new SqlCommand(@"IF OBJECT_ID('dbo.Statistika') IS NULL
CREATE TABLE dbo.Statistika(
    Dovr NVARCHAR(20) NOT NULL,
    Bas DATE NOT NULL,
    Bitis DATE NOT NULL,
    GunSayi INT NOT NULL,
    Faiz DECIMAL(5,1) NOT NULL,
    Yenilendi DATETIME NOT NULL DEFAULT GETDATE(),
    PRIMARY KEY (Dovr, Bas))", c).ExecuteNonQuery();
        }
    }

    void BtnSave_Click(object sender, EventArgs e)
    {
        var secilen = dtpTarix.Value.Date;
        if (secilen > DateTime.Today)
        {
            MessageBox.Show("Gələcək tarixi yazmaq olmaz!\nYalnız bu günü və ya keçmiş tarixi seçə bilərsiniz.",
                "Tarix xətası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            tarixDeyisir = true; dtpTarix.Value = DateTime.Today; tarixDeyisir = false;
            TarixYaz();
            return;
        }

        int duzgun = 0;
        var vaxtlar = new TimeSpan[aktlar.Length];
        for (int i = 0; i < aktlar.Length; i++)
        {
            var t = dtpVaxt[i].Value.TimeOfDay;
            t = new TimeSpan(t.Hours, t.Minutes, t.Seconds);
            vaxtlar[i] = t;
            if (t >= aktlar[i].Bas && t <= aktlar[i].Son) duzgun++;
        }
        decimal faiz = Math.Round(duzgun * 100m / aktlar.Length, 1);   // 8 fəaliyyət, hər biri 12.5%

        try
        {
            using var c = new SqlConnection(Conn);
            c.Open();
            string names = string.Join(",", aktlar.Select(a => a.Sutun));
            string pars = string.Join(",", aktlar.Select((a, i) => "@v" + i));
            var yoxla = new SqlCommand("SELECT COUNT(*) FROM dbo.Gundelik WHERE Tarix=@t", c);
            yoxla.Parameters.Add("@t", SqlDbType.Date).Value = secilen;
            if ((int)yoxla.ExecuteScalar() > 0)
            {
                MessageBox.Show($"{secilen:dd.MM.yyyy} tarixi üçün artıq qeyd var!\nBir gün yalnız bir dəfə əlavə oluna bilər.",
                    "Təkrar tarix", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string sql = $"INSERT INTO dbo.Gundelik (Tarix,{names},Faiz) VALUES (@Tarix,{pars},@Faiz)";
            using var cmd = new SqlCommand(sql, c);
            cmd.Parameters.Add("@Tarix", SqlDbType.Date).Value = secilen;
            for (int i = 0; i < vaxtlar.Length; i++)
                cmd.Parameters.Add("@v" + i, SqlDbType.Time).Value = vaxtlar[i];
            var pf = cmd.Parameters.Add("@Faiz", SqlDbType.Decimal);
            pf.Precision = 5; pf.Scale = 1; pf.Value = faiz;
            cmd.ExecuteNonQuery();

            YenileHamisi();
            MessageBox.Show($"{secilen:dd.MM.yyyy} tarixi üçün qeydlər saxlanıldı.\nNəticə: {faiz:0.#}%  ({duzgun}/{aktlar.Length})",
                "Uğurlu", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Yadda saxlama xətası:\n" + ex.Message, "Xəta", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void YenileHamisi()
    {
        GridYukle();
        StatYukle();
    }

    void GridYukle()
    {
        using var c = new SqlConnection(Conn);
        c.Open();
        string names = string.Join(",", aktlar.Select(a => a.Sutun));
        var da = new SqlDataAdapter($"SELECT Tarix,{names},Faiz FROM dbo.Gundelik ORDER BY Tarix DESC", c);
        var dt = new DataTable();
        da.Fill(dt);
        grid.DataSource = dt;

    }

    // Bu həftə = bazar ertəsindən bu günə, bu ay = ayın 1-dən, bu il = 1 yanvardan.
    // Faiz = dövrdəki günlük faizlərin cəmi / dövrün keçən gün sayı (qeyd edilməyən gün 0% sayılır).
    // Nəticə həm ekranda göstərilir, həm də Statistika cədvəlinə yazılır.
    void StatYukle()
    {
        var bu = DateTime.Today;
        var hefteBas = bu.AddDays(-(((int)bu.DayOfWeek + 6) % 7));
        Hesabla(0, "Heftelik", hefteBas, bu, (bu - hefteBas).Days + 1);
        Hesabla(1, "Ayliq", new DateTime(bu.Year, bu.Month, 1), bu, bu.Day);
        Hesabla(2, "Illik", new DateTime(bu.Year, 1, 1), bu, bu.DayOfYear);
    }

    void Hesabla(int idx, string dovr, DateTime bas, DateTime son, int gunSayi)
    {
        using var c = new SqlConnection(Conn);
        c.Open();
        var cmd = new SqlCommand("SELECT ISNULL(SUM(Faiz),0), COUNT(*) FROM dbo.Gundelik WHERE Tarix BETWEEN @a AND @b", c);
        cmd.Parameters.Add("@a", SqlDbType.Date).Value = bas;
        cmd.Parameters.Add("@b", SqlDbType.Date).Value = son;
        decimal cem; int say;
        using (var r = cmd.ExecuteReader())
        {
            r.Read();
            cem = r.GetDecimal(0);
            say = r.GetInt32(1);
        }
        decimal netice = Math.Round(cem / gunSayi, 1);
        lblFaiz[idx].Text = $"{netice:0.#}%";
        lblGun[idx].Text = $"{say} gün qeyd olunub";
        bars[idx].Value = (float)netice;

        var up = new SqlCommand(@"MERGE dbo.Statistika AS t USING (SELECT @d AS Dovr, @b AS Bas) AS s
ON t.Dovr = s.Dovr AND t.Bas = s.Bas
WHEN MATCHED THEN UPDATE SET Bitis=@e, GunSayi=@g, Faiz=@f, Yenilendi=GETDATE()
WHEN NOT MATCHED THEN INSERT (Dovr,Bas,Bitis,GunSayi,Faiz) VALUES (@d,@b,@e,@g,@f);", c);
        up.Parameters.Add("@d", SqlDbType.NVarChar, 20).Value = dovr;
        up.Parameters.Add("@b", SqlDbType.Date).Value = bas;
        up.Parameters.Add("@e", SqlDbType.Date).Value = son;
        up.Parameters.Add("@g", SqlDbType.Int).Value = say;
        var pf = up.Parameters.Add("@f", SqlDbType.Decimal);
        pf.Precision = 5; pf.Scale = 1; pf.Value = netice;
        up.ExecuteNonQuery();
    }
}

// Yumru künclü, rəngli faiz zolağı
class Bar : Control
{
    public Color Fill = Color.Green;
    float v;
    public float Value { get => v; set { v = value; Invalidate(); } }
    public Bar() { DoubleBuffered = true; ResizeRedraw = true; }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Color.White);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var tb = new SolidBrush(Color.FromArgb(226, 232, 240)))
        using (var p = Round(r))
            g.FillPath(tb, p);
        int w = (int)(r.Width * Math.Clamp(v, 0f, 100f) / 100f);
        if (w > 0)
        {
            var fr = new Rectangle(0, 0, Math.Max(w, r.Height), r.Height);
            using var fb = new SolidBrush(Fill);
            using var fp = Round(fr);
            g.FillPath(fb, fp);
        }
    }

    static GraphicsPath Round(Rectangle r)
    {
        int d = r.Height;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 90, 180);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 180);
        p.CloseFigure();
        return p;
    }
}
