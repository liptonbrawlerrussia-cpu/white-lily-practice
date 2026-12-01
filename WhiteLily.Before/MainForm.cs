using System;
using System.Data.SqlClient;
using System.Windows.Forms;
namespace WhiteLily.Before
{
    public sealed class MainForm : Form
    {
        private string connStr;
        private TextBox login = new TextBox();
        private TextBox pass = new TextBox();
        private Button button = new Button();
        public MainForm(string connectionString)
        {
            connStr = connectionString; button.Text = "Войти"; button.Top = 70; pass.Top = 35;
            Controls.Add(login); Controls.Add(pass); Controls.Add(button);
            button.Click += button_Click;
        }
        private void button_Click(object sender, EventArgs e)
        {
            SqlConnection connection = new SqlConnection(connStr);
            connection.Open();
            string query = "SELECT * FROM Polzovateli WHERE Login='" + login.Text + "' AND Password='" + pass.Text + "'";
            SqlCommand command = new SqlCommand(query, connection);
            SqlDataReader reader = command.ExecuteReader();
            MessageBox.Show(reader.HasRows ? "Вход выполнен" : "Отказ");
        }
    }
}
