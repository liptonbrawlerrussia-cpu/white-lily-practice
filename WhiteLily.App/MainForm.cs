using System;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using WhiteLily.Crm;

namespace WhiteLily.App
{
    public sealed class MainForm : Form
    {
        private readonly IAuthService _auth;
        private readonly IOrderReader _orders;
        private readonly TextBox _login = new TextBox{Name = "LoginInput", Dock = DockStyle.Fill};
        private readonly TextBox _password = new TextBox{Name = "PasswordInput", Dock = DockStyle.Fill, UseSystemPasswordChar = true};
        private readonly Label _status = new Label{Name = "StatusLabel", AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 8)};
        private readonly DataGridView _grid = new DataGridView{Name = "OrdersGrid", Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill};
        public MainForm(IAuthService auth, IOrderReader orders)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
            _orders = orders ?? throw new ArgumentNullException(nameof(orders));
            Text = "Белая лилия — учебная CRM, вариант 1";
            Font = new Font("Segoe UI", 10F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1000, 620);
            MinimumSize = new Size(850, 500);
            StartPosition = FormStartPosition.CenterScreen;
            var layout = new TableLayoutPanel{Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 2, RowCount = 6};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int index = 0; index < 5; index++)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }

            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(new Label{Text = "Логин", AutoSize = true}, 0, 0);
            layout.Controls.Add(_login, 1, 0);
            layout.Controls.Add(new Label{Text = "Пароль", AutoSize = true}, 0, 1);
            layout.Controls.Add(_password, 1, 1);
            var signIn = new Button{Name = "SignInButton", Text = "Проверить вход", AutoSize = true, Margin = new Padding(0, 10, 0, 5)};
            signIn.Click += SignInClick;
            layout.Controls.Add(signIn, 1, 2);
            var load = new Button{Name = "LoadOrdersButton", Text = "Загрузить заказы за 2026 год", AutoSize = true, Margin = new Padding(0, 5, 0, 5)};
            load.Click += LoadOrdersClick;
            layout.Controls.Add(load, 1, 3);
            layout.Controls.Add(_status, 0, 4);
            layout.SetColumnSpan(_status, 2);
            layout.Controls.Add(_grid, 0, 5);
            layout.SetColumnSpan(_grid, 2);
            Controls.Add(layout);
            AcceptButton = signIn;
        }

        private void SignInClick(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_login.Text) || string.IsNullOrEmpty(_password.Text))
            {
                _status.Text = "Заполните логин и пароль.";
                return;
            }

            try
            {
                _status.Text = _auth.CheckUser(_login.Text, _password.Text) ? "Вход выполнен." : "Неверный логин или пароль.";
            }
            catch (SqlException error)
            {
                ShowDataError(error);
            }
            catch (InvalidOperationException error)
            {
                ShowDataError(error);
            }
        }

        private void LoadOrdersClick(object sender, EventArgs e)
        {
            try
            {
                _grid.DataSource = _orders.GetOrdersWithUsers(new DateTime(2026, 1, 1), new DateTime(2027, 1, 1));
                _status.Text = "Заказы загружены одним запросом с INNER JOIN.";
            }
            catch (SqlException error)
            {
                ShowDataError(error);
            }
            catch (InvalidOperationException error)
            {
                ShowDataError(error);
            }
        }

        private void ShowDataError(Exception error)
        {
            Trace.TraceError(error.ToString());
            _status.Text = "База данных недоступна. Проверьте запуск учебного экземпляра.";
        }
    }
}
