
using System;
using System.IO;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

namespace toli_bichig
{
    public partial class Form1 : Form
    {
        private string dbPath = "";
        private string savedDbPath = "";
        private string connStr = "";
        private string savedConnStr = "";

        private TextBox txtSearch;
        private TextBox txtEnglish;
        private TextBox txtRussian;
        private TextBox txtMongolian;

        private ComboBox cmbLanguage;
        private DataGridView grid;
        private DataGridView savedGrid;
        private ListBox savedList;
        private Label lblTotal;

        private long selectedId = -1;

        public Form1()
        {
            InitializeComponent();

            try
            {
                InitializeDatabase();
                SetupControls();
                AddDefaultWords();
                LoadWords();
                LoadSavedWords();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Алдаа");
            }
        }

        // ӨГӨГДЛИЙН САН
        private void InitializeDatabase()
        {
            string appDir =
                AppDomain.CurrentDomain.BaseDirectory;

            string dataDir = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "Toli");

            Directory.CreateDirectory(dataDir);

            dbPath = Path.Combine(dataDir, "dict.db");
            savedDbPath = Path.Combine(dataDir, "saved.db");

            if (!File.Exists(dbPath))
            {
                string source = Path.Combine(appDir, "dict.db");

                if (File.Exists(source))
                    File.Copy(source, dbPath);
                else
                    SQLiteConnection.CreateFile(dbPath);
            }

            if (!File.Exists(savedDbPath))
            {
                string source = Path.Combine(appDir, "saved.db");

                if (File.Exists(source))
                    File.Copy(source, savedDbPath);
                else
                    SQLiteConnection.CreateFile(savedDbPath);
            }

            connStr = $"Data Source={dbPath};Version=3;";
            savedConnStr =
                $"Data Source={savedDbPath};Version=3;";

            Execute(connStr,
                "CREATE TABLE IF NOT EXISTS words (" +
                "id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "english TEXT NOT NULL," +
                "russian TEXT NOT NULL," +
                "mongolian TEXT NOT NULL)");

     
            Execute(savedConnStr,
    "CREATE TABLE IF NOT EXISTS saved_words (" +
    "id INTEGER PRIMARY KEY AUTOINCREMENT," +
    "eng TEXT NOT NULL," +
    "mon TEXT NOT NULL," +
    "rus TEXT NOT NULL," +
    "saved_at TEXT DEFAULT CURRENT_TIMESTAMP)");
        }

        // SQL КОМАНД АЖИЛЛУУЛАХ
        private void Execute(
            string connection,
            string sql,
            params object[] values)
        {
            using (SQLiteConnection con =
                new SQLiteConnection(connection))
            {
                con.Open();

                using (SQLiteCommand cmd =
                    new SQLiteCommand(sql, con))
                {
                    for (int i = 0; i < values.Length; i++)
                    {
                        cmd.Parameters.AddWithValue(
                            "@p" + i, values[i]);
                    }

                    cmd.ExecuteNonQuery();
                }
            }
        }

        // FORM ДОТОРХ БҮХ CONTROL-ЫГ ОЛОХ
        private IEnumerable<Control> GetControls(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                yield return control;

                foreach (Control child in GetControls(control))
                    yield return child;
            }
        }

        // ТОВЧ БОЛОН ТАЛБАРУУДЫГ ТОХИРУУЛАХ
        private void SetupControls()
        {
            var controls = GetControls(this).ToList();

            var boxes = controls.OfType<TextBox>()
                .OrderBy(x => x.PointToScreen(Point.Empty).Y)
                .ToList();

            txtSearch = boxes[0];

            var inputs = boxes.Skip(1)
                .OrderBy(x => x.PointToScreen(Point.Empty).X)
                .ToList();

            txtEnglish = inputs[0];
            txtRussian = inputs[1];
            txtMongolian = inputs[2];

            var grids = controls.OfType<DataGridView>()
                .OrderBy(x => x.PointToScreen(Point.Empty).X)
                .ToList();

            grid = grids.First();
            savedGrid = grids.Skip(1).FirstOrDefault();

            savedList = controls.OfType<ListBox>()
                .FirstOrDefault();

            cmbLanguage = controls.OfType<ComboBox>()
                .First();

            lblTotal = controls.OfType<Label>()
                .FirstOrDefault(x => x.Text.StartsWith("Нийт"));

            txtSearch.Clear();
            txtEnglish.Clear();
            txtRussian.Clear();
            txtMongolian.Clear();

            cmbLanguage.Items.Clear();

            cmbLanguage.Items.AddRange(new object[]
            {
                "Бүгд",
                "Англи",
                "Орос",
                "Монгол"
            });

            cmbLanguage.SelectedIndex = 0;
            cmbLanguage.DropDownStyle =
                ComboBoxStyle.DropDownList;

            grid.Columns.Clear();
            grid.AutoGenerateColumns = true;
            grid.AllowUserToAddRows = false;
            grid.ReadOnly = true;
            grid.MultiSelect = false;

            grid.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            grid.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            grid.BackgroundColor = Color.White;

            if (savedGrid == null && savedList == null)
            {
                savedList = new ListBox();
                savedList.Location = new Point(
                    grid.Right + 20, grid.Top);

                savedList.Size = new Size(180, 170);

                Controls.Add(savedList);
                savedList.BringToFront();
            }

            foreach (Button btn in controls.OfType<Button>())
            {
                string text = btn.Text.Trim();

                if (text.Contains("Нэмэх"))
                    btn.Click += AddWord;

                else if (text == "Засах")
                    btn.Click += EditWord;

                else if (text == "Устгах")
                    btn.Click += DeleteWord;

                else if (text == "Цэвэрлэх")
                    btn.Click += ClearInputs;

                else if (text == "Санах")
                    btn.Click += SaveWord;
            }

            txtSearch.TextChanged +=
                (s, e) => LoadWords();

            cmbLanguage.SelectedIndexChanged +=
                (s, e) => LoadWords();

            grid.CellClick += SelectWord;

            // ТАЙЛБАР ТОВЧ
            Button btnAbout = controls.OfType<Button>()
                .FirstOrDefault(b => b.Text.Trim() == "Тайлбар");

            if (btnAbout == null)
            {
                btnAbout = new Button();

                btnAbout.Name = "btnAbout";
                btnAbout.Text = "Тайлбар";
                btnAbout.Size = new Size(95, 27);

                btnAbout.Location = new Point(480, 420);

                btnAbout.Anchor =
                    AnchorStyles.Top | AnchorStyles.Left;

                btnAbout.BackColor = Color.LightBlue;

                Controls.Add(btnAbout);
            }

            btnAbout.Click += ShowAbout;
            btnAbout.BringToFront();
        }
        // АНХНЫ ҮГСИЙГ НЭМЭХ
        private void AddDefaultWords()
        {
            // Нэг удаа нэмээд дахин автоматаар нэмэхгүй.
            string marker = Path.Combine(
                Path.GetDirectoryName(dbPath),
                "default_words_added.txt");

            if (File.Exists(marker))
                return;

            string[,] words =
            {
                {"One", "Один", "Нэг"},
                {"Two", "Два", "Хоёр"},
                {"Three", "Три", "Гурав"},
                {"Book", "Книга", "Ном"},
                {"Apple", "Яблоко", "Алим"},
                {"Water", "Вода", "Ус"},
                {"Sun", "Солнце", "Нар"},
                {"Moon", "Луна", "Сар"},
                {"School", "Школа", "Сургууль"},
                {"Teacher", "Учитель", "Багш"},
                {"Student", "Ученик", "Сурагч"},
                {"Mother", "Мама", "Ээж"},
                {"Father", "Папа", "Аав"},
                {"Friend", "Друг", "Найз"},
                {"Computer", "Компьютер", "Компьютер"},
                {"Cat", "Кошка", "Муур"},
                {"Dog", "Собака", "Нохой"},
                {"Flower", "Цветок", "Цэцэг"},
                {"House", "Дом", "Байшин"},
                {"Car", "Машина", "Машин"},
                {"Table", "Стол", "Ширээ"},
                {"Chair", "Стул", "Сандал"},
                {"Window", "Окно", "Цонх"},
                {"Door", "Дверь", "Хаалга"},
                {"Milk", "Молоко", "Сүү"},
                {"Bread", "Хлеб", "Талх"},
                {"Tree", "Дерево", "Мод"},
                {"Snow", "Снег", "Цас"},
                {"Rain", "Дождь", "Бороо"},
                {"Love", "Любовь", "Хайр"}
            };

            for (int i = 0; i < words.GetLength(0); i++)
            {
                Execute(connStr,
                    "INSERT INTO words " +
                    "(english, russian, mongolian) " +
                    "SELECT @p0, @p1, @p2 " +
                    "WHERE NOT EXISTS (" +
                    "SELECT 1 FROM words " +
                    "WHERE LOWER(english)=LOWER(@p0))",
                    words[i, 0],
                    words[i, 1],
                    words[i, 2]);
            }

            File.WriteAllText(marker, "1");
        }

        // ҮГС ХАРУУЛАХ, ХАЙХ

        private void LoadWords()
        {
            try
            {
                using (SQLiteConnection con =
                    new SQLiteConnection(connStr))
                {
                    con.Open();

                    string sql =
                        "SELECT id, english, russian, mongolian " +
                        "FROM words WHERE 1=1";

                    string word = txtSearch.Text.Trim();

                    if (word != "")
                    {
                        switch (cmbLanguage.SelectedIndex)
                        {
                            case 1:
                                sql += " AND english LIKE @word";
                                break;

                            case 2:
                                sql += " AND russian LIKE @word";
                                break;

                            case 3:
                                sql += " AND mongolian LIKE @word";
                                break;

                            default:
                                sql += " AND (english LIKE @word " +
                                       "OR russian LIKE @word " +
                                       "OR mongolian LIKE @word)";
                                break;
                        }
                    }

                    sql += " ORDER BY id";

                    using (SQLiteCommand cmd =
                        new SQLiteCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue(
                            "@word", "%" + word + "%");

                        using (SQLiteDataAdapter da =
                            new SQLiteDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);

                            grid.DataSource = dt;
                        }
                    }

                    grid.Columns["id"].HeaderText = "№";
                    grid.Columns["english"].HeaderText = "Англи";
                    grid.Columns["russian"].HeaderText = "Орос";
                    grid.Columns["mongolian"].HeaderText = "Монгол";

                    // Хэлний сонголтоор багана харуулах
                    int language = cmbLanguage.SelectedIndex;

                    grid.Columns["id"].Visible = true;

                    grid.Columns["english"].Visible =
                        language == 0 || language == 1;

                    grid.Columns["russian"].Visible =
                        language == 0 || language == 2;

                    grid.Columns["mongolian"].Visible =
                        language == 0 || language == 3;

                    grid.AutoSizeColumnsMode =
                        DataGridViewAutoSizeColumnsMode.Fill;

                    grid.Columns["id"].FillWeight = 15;

                    grid.ClearSelection();
                    selectedId = -1;

                    using (SQLiteCommand cmd =
                        new SQLiteCommand(
                            "SELECT COUNT(*) FROM words", con))
                    {
                        if (lblTotal != null)
                        {
                            lblTotal.Text =
                                "Нийт: " +
                                cmd.ExecuteScalar() + " үг";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Алдаа");
            }
        }


        // ХООСОН ТАЛБАР ШАЛГАХ
        private bool CheckInputs()
        {
            if (string.IsNullOrWhiteSpace(txtEnglish.Text) ||
                string.IsNullOrWhiteSpace(txtRussian.Text) ||
                string.IsNullOrWhiteSpace(txtMongolian.Text))
            {
                MessageBox.Show(
                    "Гурван хэлний үгийг бүрэн оруулна уу!");

                return false;
            }

            return true;
        }

        // НЭМЭХ ТОВЧ
        private void AddWord(object sender, EventArgs e)
        {
            if (!CheckInputs())
                return;

            try
            {
                Execute(connStr,
                    "INSERT INTO words " +
                    "(english, russian, mongolian) " +
                    "VALUES (@p0, @p1, @p2)",
                    txtEnglish.Text.Trim(),
                    txtRussian.Text.Trim(),
                    txtMongolian.Text.Trim());

                txtSearch.Clear();
                ClearInputs(null, EventArgs.Empty);
                LoadWords();

                MessageBox.Show(
                    "Шинэ үг амжилттай нэмэгдлээ!");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // ХҮСНЭГТЭЭС ҮГ СОНГОХ
        private void SelectWord(
            object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            DataGridViewRow row = grid.Rows[e.RowIndex];

            selectedId =
                Convert.ToInt64(row.Cells["id"].Value);

            txtEnglish.Text =
                Convert.ToString(row.Cells["english"].Value);

            txtRussian.Text =
                Convert.ToString(row.Cells["russian"].Value);

            txtMongolian.Text =
                Convert.ToString(row.Cells["mongolian"].Value);
        }

        // ЗАСАХ ТОВЧ
        private void EditWord(object sender, EventArgs e)
        {
            if (selectedId == -1)
            {
                MessageBox.Show("Засах үгээ сонгоно уу!");
                return;
            }

            if (!CheckInputs())
                return;

            try
            {
                Execute(connStr,
                    "UPDATE words SET english=@p0, " +
                    "russian=@p1, mongolian=@p2 " +
                    "WHERE id=@p3",
                    txtEnglish.Text.Trim(),
                    txtRussian.Text.Trim(),
                    txtMongolian.Text.Trim(),
                    selectedId);

                ClearInputs(null, EventArgs.Empty);
                LoadWords();

                MessageBox.Show("Үг амжилттай засагдлаа!");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // УСТГАХ ТОВЧ
        private void DeleteWord(object sender, EventArgs e)
        {
            if (selectedId == -1)
            {
                MessageBox.Show("Устгах үгээ сонгоно уу!");
                return;
            }

            DialogResult result = MessageBox.Show(
                "Сонгосон үгийг устгах уу?",
                "Устгах",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
                return;

            try
            {
                Execute(connStr,
                    "DELETE FROM words WHERE id=@p0",
                    selectedId);

                ClearInputs(null, EventArgs.Empty);
                LoadWords();

                MessageBox.Show("Үг устгагдлаа!");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // ЦЭВЭРЛЭХ ТОВЧ
        private void ClearInputs(object sender, EventArgs e)
        {
            txtEnglish.Clear();
            txtRussian.Clear();
            txtMongolian.Clear();

            selectedId = -1;

            grid.ClearSelection();
            txtEnglish.Focus();
        }

        // САНАХ ТОВЧ
        private void SaveWord(object sender, EventArgs e)
        {
            if (!CheckInputs())
                return;

            try
            {
                Execute(savedConnStr,
                    "INSERT INTO saved_words (eng, rus, mon) " +
                    "SELECT @p0, @p1, @p2 " +
                    "WHERE NOT EXISTS (" +
                    "SELECT 1 FROM saved_words " +
                    "WHERE eng=@p0 AND rus=@p1 AND mon=@p2)",
                    txtEnglish.Text.Trim(),
                    txtRussian.Text.Trim(),
                    txtMongolian.Text.Trim());

                LoadSavedWords();

                MessageBox.Show(
                    "Үгийг санасан үгсэд хадгаллаа!");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // САНАСАН ҮГС ХАРУУЛАХ
        private void LoadSavedWords()
        {
            try
            {
                DataTable dt = new DataTable();

                using (SQLiteConnection con =
                    new SQLiteConnection(savedConnStr))
                {
                    con.Open();

                    string sql =
    "SELECT eng || ' - ' || " +
    "rus || ' - ' || mon " +
    "AS saved_word FROM saved_words";

                    using (SQLiteDataAdapter da =
                        new SQLiteDataAdapter(sql, con))
                    {
                        da.Fill(dt);
                    }
                }

                if (savedGrid != null)
                {
                    savedGrid.Columns.Clear();
                    savedGrid.AutoGenerateColumns = true;
                    savedGrid.DataSource = dt;

                    savedGrid.Columns[0].HeaderText =
                        "Санасан үгс";

                    savedGrid.AllowUserToAddRows = false;
                    savedGrid.ReadOnly = true;
                    savedGrid.RowHeadersVisible = false;

                    savedGrid.AutoSizeColumnsMode =
                        DataGridViewAutoSizeColumnsMode.Fill;
                }
                else if (savedList != null)
                {
                    savedList.Items.Clear();

                    foreach (DataRow row in dt.Rows)
                    {
                        savedList.Items.Add(
                            row["saved_word"].ToString());
                    }

                    if (savedList.Items.Count == 0)
                        savedList.Items.Add("Хоосон");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // ТАЙЛБАР ТОВЧ
        private void ShowAbout(object sender, EventArgs e)
        {
            MessageBox.Show(
                "ГУРВАН ХЭЛНИЙ ТОЛЬ БИЧИГ\n\n" +
                "Хөгжүүлсэн: Г.Чулуунчимэг\n" +
                "Сургууль: МУБИС\n" +
                "Бүлэг: МЗБ-3\n" +
                "Хувилбар: 1.0\n" +
                "Он: 2026\n\n" +
                "Энэхүү программ нь Англи, Орос, " +
                "Монгол хэлний үг хайх, нэмэх, " +
                "засах, устгах, хадгалах зориулалттай.\n\n" +
                "Ашигласан технологи: C#, SQLite",
                "Программын тайлбар",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        // ХУУЧИН DESIGNER EVENT-ҮҮД
        private void Form1_Load(object sender, EventArgs e)
        {
        }

        private void textBox2_TextChanged(
            object sender, EventArgs e)
        {
        }

        private void textBox3_TextChanged(
            object sender, EventArgs e)
        {
        }

        private void dataGridView1_CellContentClick(
            object sender, DataGridViewCellEventArgs e)
        {
        }

        private void dataGridView1_CellContentClick_1(
            object sender, DataGridViewCellEventArgs e)
        {
        }

        private void label4_Click(
            object sender, EventArgs e)
        {
        }

        private void label6_Click(
            object sender, EventArgs e)
        {
        }
    }
}
