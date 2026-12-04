using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace UP02._01_Stepanets.pages
{
    /// <summary>
    /// Логика взаимодействия для LoginPage.xaml
    /// </summary>
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Выполняет проверку введенных логина и пароля по базе данных и авторизует пользователя в системе.
        /// </summary>
        /// <param name="sender">Кнопка «Войти», инициировавшая событие.</param>
        /// <param name="e">Аргументы события нажатия кнопки.</param>
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Пожалуйста, введите логин и пароль для входа в систему.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var user = Core.Context.Users.ToList().FirstOrDefault(u => u.Login.Trim() == login && u.Password.Trim() == password);

            if (user == null)
            {
                MessageBox.Show("Неверный логин или пароль. Проверьте правильность введенных данных и повторите попытку.", "Ошибка авторизации",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Core.CurrentUser = user;
            NavigationService.Navigate(new ProductsPage());
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            Core.CurrentUser = null;
            NavigationService.Navigate(new ProductsPage());
        }
    }
}
