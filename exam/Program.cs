using System;
using System.Windows.Forms;

namespace TravelAgencyWF
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            using var loginForm = new LoginForm();
            if (loginForm.ShowDialog() == DialogResult.OK && loginForm.AuthenticatedUser != null)
            {
                Application.Run(new Form1(loginForm.AuthenticatedUser));
            }
        }
    }
}
