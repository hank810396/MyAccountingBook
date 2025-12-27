using MyAccountingBook.Properties;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace MyAccountingBook
{
    public partial class FrmAccountingBook : Form
    {
        public int CurrentUserID { get; set; }
        public string CurrentUserName { get; set; }
        public FrmAccountingBook(int id, string name)
        {
            InitializeComponent();

            this.CurrentUserID = id;
            this.CurrentUserName = name;
            this.rbExpense.Checked = true;
            LoadDataToDatagridview();
            UpdateTotalBalance();
            LoadUserPhoto();
            labUsername.Text = $"{this.CurrentUserName}";
        }
        private void UpdateTotalBalance()
        {
            try
            {
                string connstring = Settings.Default.MyAccountingBook;

                using (SqlConnection conn = new SqlConnection(connstring))
                {
                    conn.Open();

                    SqlCommand command = new SqlCommand("SELECT SUM(Amount) FROM Records WHERE UserID = @uid", conn);
                    command.Parameters.AddWithValue("@uid", this.CurrentUserID);

                    object result = command.ExecuteScalar();
                    decimal balance = result != DBNull.Value ? Convert.ToDecimal(result) : 0;

                    this.labTotalBalance.Text = $"{balance:C0}";
                    this.labTotalBalance.ForeColor = balance < 0 ? System.Drawing.Color.Red : System.Drawing.Color.Green;
                }
            }

            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }//更新結餘
        private void LoadDataToDatagridview() //載入資料到DataGridView
        {
            try
            {
                string connstring = Settings.Default.MyAccountingBook;

                using (SqlConnection conn = new SqlConnection(connstring))
                {
                    conn.Open();

                    SqlDataAdapter adapter = new SqlDataAdapter
                        (@"SELECT R.RecordID, R.RecordDate AS '日期', R.Amount AS '金額', C.CategoryName AS '類別', R.Note AS '備註', R.UserID
                           FROM Records R
                           JOIN Categories C 
                           ON R.CategoryID = C.CategoryID
                           WHERE R.UserID = @uid", conn);

                    adapter.SelectCommand.Parameters.AddWithValue("@uid", this.CurrentUserID);

                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    this.dataGridView1.DataSource = dt;

                    // 隱藏ID欄位
                    if (dataGridView1.Columns.Contains("RecordID")) dataGridView1.Columns["RecordID"].Visible = false;
                    if (dataGridView1.Columns.Contains("UserID")) dataGridView1.Columns["UserID"].Visible = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
        private void LoadCategoryToComboBox(bool isIncomeParam) //載入類別到ComboBox
        {
            try
            {
                string connstring = Settings.Default.MyAccountingBook;

                using (SqlConnection conn = new SqlConnection(connstring))
                {
                    conn.Open();
                    int typeValue = isIncomeParam ? 1 : 0;

                    SqlCommand command = new SqlCommand("SELECT CategoryID, CategoryName FROM Categories WHERE CategoryType = @type", conn);
                    command.Parameters.Add("@type", SqlDbType.Int).Value = typeValue;

                    SqlDataReader dataReader = command.ExecuteReader();

                    this.cmbCategory.DataSource = null;
                    this.cmbCategory.Items.Clear();

                    while (dataReader.Read())
                    {
                        CategoryItem item = new CategoryItem()
                        {
                            ID = (int)dataReader["CategoryID"],
                            Name = $"{dataReader["CategoryName"].ToString()}"
                        };
                        this.cmbCategory.Items.Add(item);
                    }
                    if (this.cmbCategory.Items.Count > 0)
                        this.cmbCategory.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btnAdd_Click(object sender, System.EventArgs e)
        {
            if (this.cmbCategory.SelectedItem == null)
            {
                MessageBox.Show("請選擇類別");
                return;
            }

            if (!decimal.TryParse(this.txtAmount.Text, out decimal amount) || amount <= 0)
            {
                MessageBox.Show("請輸入大於 0 的有效金額");
                return;
            }

            CategoryItem selectedCategory = (CategoryItem)this.cmbCategory.SelectedItem;

            try
            {
                string connstring = Settings.Default.MyAccountingBook;
                using (SqlConnection conn = new SqlConnection(connstring))
                {
                    conn.Open();
                    SqlCommand command = new SqlCommand();
                    command.Connection = conn;
                    command.CommandText = "Insert Into Records(RecordDate, Amount, Note, UserID, CategoryID) Values (@RecordDate, @Amount, @Note, @UserID, @CategoryID)";

                    decimal finalAmount = rbExpense.Checked ? -Math.Abs(amount) : Math.Abs(amount); //支出為負數，收入為正數

                    command.Parameters.Add("@RecordDate", SqlDbType.DateTime).Value = this.dtpRecordDate.Value;
                    command.Parameters.Add("@Note", SqlDbType.NVarChar, 50).Value = (object)this.txtNote.Text;
                    command.Parameters.Add("@UserID", SqlDbType.Int).Value = this.CurrentUserID;
                    command.Parameters.Add("@CategoryID", SqlDbType.Int).Value = selectedCategory.ID;
                    command.Parameters.Add("@Amount", SqlDbType.Decimal).Value = finalAmount;

                    command.ExecuteNonQuery();

                    MessageBox.Show("新增成功");

                    btnClear_Click(null, null);
                    LoadDataToDatagridview();
                    UpdateTotalBalance();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("資料寫入錯誤：" + ex.Message);
            }

        }//新增

        private void btnClear_Click(object sender, EventArgs e)
        {
            this.dtpRecordDate.Value = DateTime.Now;
            this.txtAmount.Text = string.Empty;
            this.cmbCategory.SelectedIndex = 0;
            this.txtNote.Text = string.Empty;
        }//清除

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (this.dataGridView1.CurrentRow == null)
            {
                MessageBox.Show("請先選擇要刪除的資料列");
                return;
            }

            try
            {
                var selectedId = this.dataGridView1.CurrentRow.Cells["RecordID"].Value;

                string connstring = Settings.Default.MyAccountingBook;

                using (SqlConnection conn = new SqlConnection(connstring))
                {
                    conn.Open();
                    SqlCommand command = new SqlCommand();
                    command.Connection = conn;
                    command.CommandText = "DELETE FROM Records WHERE RecordID = @id";
                    command.Parameters.AddWithValue("@id", selectedId);

                    command.ExecuteNonQuery();

                    MessageBox.Show("刪除成功");

                    LoadDataToDatagridview();
                    UpdateTotalBalance();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }//刪除

        private void Logout_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("確定要登出嗎？", "登出確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                Form loginForm = Application.OpenForms["FrmLogin"];

                FrmLogin frmLogin = new FrmLogin();

                frmLogin.ClearLoginInfo();
                frmLogin.Show();

                this.Close();
            }
        }//登出

        private void close_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }//關閉視窗

        private void rbIncome_CheckedChanged(object sender, EventArgs e)
        {
            if (rbIncome.Checked) LoadCategoryToComboBox(true);
        }//選擇收入分類

        private void rbExpense_CheckedChanged(object sender, EventArgs e)
        {
            if (rbExpense.Checked) LoadCategoryToComboBox(false);
        }//選擇支出分類

        private void dataGridView1_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (this.dataGridView1.Columns[e.ColumnIndex].Name == "金額" && e.Value != null)
            {
                if (decimal.TryParse(e.Value.ToString(), out decimal val) && val < 0)
                {
                    e.CellStyle.ForeColor = System.Drawing.Color.Red;
                }
                else
                {
                    e.CellStyle.ForeColor = System.Drawing.Color.Green;
                }
            }
        }

        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;
            DataGridViewRow row = this.dataGridView1.Rows[e.RowIndex];
            this.dtpRecordDate.Value = Convert.ToDateTime(row.Cells["日期"].Value);
            decimal amount = Convert.ToDecimal(row.Cells["金額"].Value);
            this.txtAmount.Text = Math.Abs(amount).ToString();

            if (amount < 0)
                this.rbExpense.Checked = true;
            else
                this.rbIncome.Checked = true;

            this.txtNote.Text = row.Cells["備註"].Value.ToString();

            string categoryName = row.Cells["類別"].Value.ToString();
            foreach (CategoryItem item in cmbCategory.Items)
            {
                if (item.Name == categoryName)
                {
                    cmbCategory.SelectedItem = item;
                    break;
                }
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (this.dataGridView1.CurrentRow == null)
            {
                MessageBox.Show("請先選擇要修改的資料列");
                return;
            }

            if (!decimal.TryParse(this.txtAmount.Text, out decimal amount) || amount <= 0)
            {
                MessageBox.Show("請輸入大於 0 的有效金額");
                return;
            }

            var selectedRecordId = this.dataGridView1.CurrentRow.Cells["RecordID"].Value;
            CategoryItem selectedCategory = (CategoryItem)this.cmbCategory.SelectedItem;
            try
            {
                string connstring = Settings.Default.MyAccountingBook;
                using (SqlConnection conn = new SqlConnection(connstring))
                {
                    conn.Open();
                    SqlCommand command = new SqlCommand(@"UPDATE Records 
                SET RecordDate = @RecordDate, Amount = @Amount, Note = @Note, CategoryID = @CategoryID 
                WHERE RecordID = @ID", conn);

                    decimal finalAmount = rbExpense.Checked ? -Math.Abs(amount) : Math.Abs(amount);

                    command.Parameters.AddWithValue("@RecordDate", this.dtpRecordDate.Value);
                    command.Parameters.AddWithValue("@Note", (object)this.txtNote.Text);
                    command.Parameters.AddWithValue("@ID", selectedRecordId);
                    command.Parameters.AddWithValue("@CategoryID", selectedCategory.ID);
                    command.Parameters.AddWithValue("@Amount", finalAmount);

                    command.ExecuteNonQuery();

                    MessageBox.Show("修改成功");

                    LoadDataToDatagridview();
                    UpdateTotalBalance();
                    btnClear_Click(null, null);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }//修改

        private void Chart_Click(object sender, EventArgs e)
        {
            FrmAnalysis f = new FrmAnalysis(this.CurrentUserID);
            f.Show();
        }

        private void CategoryManagemetn_Click(object sender, EventArgs e)
        {
            FrmAddCategory f = new FrmAddCategory();

            if (f.ShowDialog() == DialogResult.OK)
            {
                LoadCategoryToComboBox(this.rbIncome.Checked);
            }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            FrmAddCategory f = new FrmAddCategory();

            if (f.ShowDialog() == DialogResult.OK)
            {
                LoadCategoryToComboBox(this.rbIncome.Checked);
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            FrmAnalysis f = new FrmAnalysis(this.CurrentUserID);
            f.Show();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("確定要登出嗎？", "登出確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                Form loginForm = Application.OpenForms["FrmLogin"];

                FrmLogin frmLogin = new FrmLogin();

                frmLogin.ClearLoginInfo();
                frmLogin.Show();

                this.Close();
            }
        }

        private void btnphoto_Click(object sender, EventArgs e)
        {
            if (this.openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                this.pictureBox1.Image = Image.FromFile(this.openFileDialog1.FileName);
            }

            try
            {
                string connString = Settings.Default.MyAccountingBook;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    SqlCommand command = new SqlCommand();
                    command.Connection = conn;
                    command.CommandText = $"UPDATE Users SET Photo = @Photo WHERE UserID = @UserID";

                    byte[] bytes;
                    System.IO.MemoryStream ms = new System.IO.MemoryStream();
                    this.pictureBox1.Image.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
                    bytes = ms.GetBuffer();

                    command.Parameters.Add("@Photo", SqlDbType.VarBinary).Value = bytes;
                    command.Parameters.Add("@UserID", SqlDbType.Int).Value = this.CurrentUserID;

                    command.ExecuteNonQuery();

                    MessageBox.Show("更換大頭照成功");

                }
            }

            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }


        }
        private void LoadUserPhoto()
        {
            try
            {
                string connString = Settings.Default.MyAccountingBook;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    SqlCommand command = new SqlCommand("SELECT Photo FROM Users WHERE UserID = @UserID", conn);

                    command.Parameters.AddWithValue("@UserID", this.CurrentUserID);

                    object result = command.ExecuteScalar();

                    if (result != null && result != DBNull.Value)
                    {
                        byte[] photoData = (byte[])result;

                        using (System.IO.MemoryStream ms = new System.IO.MemoryStream(photoData))
                        {
                            this.pictureBox1.Image = Image.FromStream(ms);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }

        private void menuStrip1_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.DrawLine(new Pen(Color.LightGray, 1), 0, menuStrip1.Height - 1, menuStrip1.Width, menuStrip1.Height - 1);
        }
    }
}

