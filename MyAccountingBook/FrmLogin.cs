using MyAccountingBook.Properties;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace MyAccountingBook
{
    public partial class FrmLogin : Form
    {
        public FrmLogin()
        {
            InitializeComponent();
        }
        public void ClearLoginInfo()
        {
            this.txtUsername.Text = string.Empty; 
            this.txtPassword.Text = string.Empty;        
        }

        private void btnLogIn_Click(object sender, EventArgs e)
        {
            try
            {
                string userName = this.txtUsername.Text;
                string password = this.txtPassword.Text;

                using (SHA256 sha256Hash = SHA256.Create())
                {
                    byte[] source = Encoding.UTF8.GetBytes(password);
                    byte[] crypto = sha256Hash.ComputeHash(source);
                    StringBuilder builder = new StringBuilder();
                    for (int i = 0; i < crypto.Length; i++)
                    {
                        builder.Append(crypto[i].ToString("x2"));
                    }
                    password = builder.ToString(); 
                }

                string connstring = Settings.Default.MyAccountingBook;

                using (SqlConnection conn = new SqlConnection(connstring))
                {
                    conn.Open();
                    SqlCommand command = new SqlCommand();
                    command.Connection = conn;
                    
                    command.CommandText = $"Select * From Users WHERE UserName = @username AND Password = @password";
                    command.Parameters.AddWithValue("@userName", userName);
                    command.Parameters.AddWithValue("@password", password);

                    SqlDataReader datareader = command.ExecuteReader();
                    
                    if (datareader.Read())
                    {   
                        int id = (int)datareader["UserID"];
                        string name = datareader["UserName"].ToString();

                        MessageBox.Show("登入成功");
                        FrmAccountingBook f = new FrmAccountingBook(id, name);
                        
                        f.Show();
                        this.Hide();
                    }

                    else
                    {
                        MessageBox.Show("登入失敗，帳號或密碼錯誤");
                    }

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }

        }

        private void btnRegister_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUsername.Text) || string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                MessageBox.Show("請輸入帳號與密碼");
                return;
            }

            try
            {
                string Username = this.txtUsername.Text;
                string Password = this.txtPassword.Text;
                using (SHA256 sha256Hash = SHA256.Create())
                {
                    byte[] source = Encoding.UTF8.GetBytes(Password);
                    byte[] crypto = sha256Hash.ComputeHash(source);

                    StringBuilder builder = new StringBuilder();
                    for (int i = 0; i < crypto.Length; i++)
                    {
                        builder.Append(crypto[i].ToString("x2"));
                    }
                    Password = builder.ToString();
                }
                string connstring = Settings.Default.MyAccountingBook;

                using (SqlConnection conn = new SqlConnection(connstring))
                {
                    conn.Open();
                    SqlCommand command = new SqlCommand();
                    command.Connection = conn;
                    command.CommandText = "InsertMember";
                    command.CommandType = CommandType.StoredProcedure;

                    command.Parameters.Add("@userName", SqlDbType.NVarChar, 16).Value = Username;
                    command.Parameters.Add("@password", SqlDbType.NVarChar, 64).Value = Password;

                    SqlParameter p1 = new SqlParameter();
                    p1.ParameterName = "@RETURN_VALUE";
                    p1.Direction = ParameterDirection.ReturnValue;
                    command.Parameters.Add(p1);

                    command.ExecuteNonQuery();

                    int result = (int)p1.Value;
                    if (result == 0)
                    {
                        MessageBox.Show("註冊成功");
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("註冊失敗，可能帳號已存在");
                    }

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
    }
}
