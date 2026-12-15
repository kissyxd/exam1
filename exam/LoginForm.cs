using Microsoft.EntityFrameworkCore;
using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TravelAgencyWF
{
    public class LoginForm : Form
    {
        private TextBox txtLogin = new() { Location = new Point(130, 30), Width = 180, Text = "admin" };
        private TextBox txtPass = new() { Location = new Point(130, 70), Width = 180, PasswordChar = '*', Text = "123" };
        private Button btnLogin = new() { Text = "Войти", Location = new Point(130, 115), Width = 180, Height = 32, BackColor = Color.SteelBlue, ForeColor = Color.White };

        public AppUser? AuthenticatedUser { get; private set; }

        public LoginForm()
        {
            Text = "Авторизация — Турагентство";
            Size = new Size(360, 210);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "Логин:", Location = new Point(30, 33), AutoSize = true });
            Controls.Add(new Label { Text = "Пароль:", Location = new Point(30, 73), AutoSize = true });
            Controls.AddRange(new Control[] { txtLogin, txtPass, btnLogin });

            btnLogin.Click += async (s, e) => await TryLoginAsync();
            AcceptButton = btnLogin;
        }

        private async Task TryLoginAsync()
        {
            btnLogin.Enabled = false;
            try
            {
                using var db = new AppDbContext();
                var user = await db.AppUsers
                    .Include(u => u.Client)
                    .FirstOrDefaultAsync(u => u.Login == txtLogin.Text.Trim() && u.Password == txtPass.Text);

                if (user != null)
                {
                    AuthenticatedUser = user;
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    MessageBox.Show("Неверный логин или пароль!\n\nТест:\nАдмин: admin / 123\nПокупатель: user / 123", "Ошибка входа", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка БД: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnLogin.Enabled = true;
            }
        }
    }
}
