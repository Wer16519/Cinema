using System.Windows.Controls;
using Cinema.Services;

namespace Cinema.Views
{
    public partial class ProfileView : UserControl
    {
        public ProfileView()
        {
            InitializeComponent();

            var user = AuthService.Instance.CurrentUser;
            if (user != null)
            {
                NameText.Text = user.FullName ?? user.Username;
                EmailText.Text = user.Email;
                RoleText.Text = user.Role == "admin" ? "Администратор" : "Пользователь";
            }
        }
    }
}