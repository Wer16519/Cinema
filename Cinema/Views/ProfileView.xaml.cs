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
                NameText.Text = string.IsNullOrEmpty(user.FullName) ? user.Username : user.FullName;
                EmailText.Text = user.Email;
                RoleText.Text = user.Role == "admin" ? "АДМИНИСТРАТОР" : "ПОЛЬЗОВАТЕЛЬ";

                CreatedAtText.Text = user.CreatedAt == default
                    ? "—"
                    : user.CreatedAt.ToString("d MMM yyyy");

                // Статистика
                try
                {
                    var db = DatabaseService.Instance;
                    var favs = db.GetUserFavorites(user.Id);
                    FavCountText.Text = favs.Count.ToString();
                }
                catch { }
            }
        }
    }
}