using MyAccountingBook.Properties;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace MyAccountingBook
{
    public partial class FrmAddCategory : Form
    {
        public FrmAddCategory()
        {
            InitializeComponent();
            LoadCategoriesToDataGridView();
        }
        private void LoadCategoriesToDataGridView()
        {
            try
            {
                string connstring = Settings.Default.MyAccountingBook;

                using (SqlConnection conn = new SqlConnection(connstring))
                {
                    conn.Open();

                    SqlDataAdapter adapter = new SqlDataAdapter("SELECT CategoryID, CategoryName AS '類別名稱', " +
                         "CASE WHEN CategoryType = 1 THEN '收入' ELSE '支出' END AS '類型' " +
                         "FROM Categories", conn);

                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    this.dataGridView1.DataSource = dt;

                    if (dataGridView1.Columns.Contains("CategoryID")) 
                    {
                        dataGridView1.Columns["CategoryID"].Visible = false;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
        private void btnOK_Click(object sender, EventArgs e)
        {
            string newCategory = this.txtCategoryName.Text.Trim();

            if (string.IsNullOrEmpty(newCategory))
            {
                MessageBox.Show("類別名稱不可為空白");
                return;
            }

            int type = rbIncome.Checked ? 1 : 0;

            try
            {
                string connstring = Settings.Default.MyAccountingBook;
                using (SqlConnection conn = new SqlConnection(connstring))
                {
                    conn.Open();

                    string checkSql = "SELECT COUNT(*) FROM Categories WHERE CategoryName = @name";
                    SqlCommand checkCmd = new SqlCommand(checkSql, conn);
                    checkCmd.Parameters.AddWithValue("@name", newCategory);

                    if ((int)checkCmd.ExecuteScalar() > 0)
                    {
                        MessageBox.Show("此類別名稱已存在");
                        return;
                    }

                    string sql = "INSERT INTO Categories (CategoryName, CategoryType) VALUES (@name, @type)";
                    SqlCommand cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@name", newCategory);
                    cmd.Parameters.AddWithValue("@type", type);

                    cmd.ExecuteNonQuery();
                    MessageBox.Show("類別新增成功！");

                    txtCategoryName.Clear();
                    LoadCategoriesToDataGridView();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btnDone_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.OK;
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (this.dataGridView1.CurrentRow == null)
            {
                MessageBox.Show("請先選擇要刪除的資料列");
                return;
            }

            try
            {
                var selectedId = this.dataGridView1.CurrentRow.Cells["CategoryID"].Value;
                var categoryName = this.dataGridView1.CurrentRow.Cells["類別名稱"].Value.ToString();

                DialogResult result = MessageBox.Show($"確定要刪除「{categoryName}」嗎？", "確認刪除", MessageBoxButtons.YesNo);
                if (result != DialogResult.Yes) return;

                string connstring = Settings.Default.MyAccountingBook;

                using (SqlConnection conn = new SqlConnection(connstring))
                {
                    conn.Open();
                    SqlCommand command = new SqlCommand();
                    command.Connection = conn;
                    command.CommandText = "DELETE FROM Categories WHERE CategoryID = @id";
                    command.Parameters.AddWithValue("@id", selectedId);

                    command.ExecuteNonQuery();

                    MessageBox.Show("刪除成功");

                    LoadCategoriesToDataGridView();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
    }
}
