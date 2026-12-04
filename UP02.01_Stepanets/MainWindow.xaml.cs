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
using UP02._01_Stepanets.pages;

namespace UP02._01_Stepanets
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigate(new LoginPage());
        }

        /// <summary>
        /// Обрабатывает переход между страницами во фрейме: обновляет заголовок окна, ФИО текущего пользователя и видимость кнопок навигации.
        /// </summary>
        /// <param name="sender">Источник события навигации.</param>
        /// <param name="e">Данные выполненного перехода, содержащие целевую страницу.</param>
        private void MainFrame_Navigated(object sender, NavigationEventArgs e)
        {
            Page currentPage = e.Content as Page;

            if (currentPage != null)
            {
                PageTitleTextBlock.Text = currentPage.Title;
                this.Title = "ООО «СтройМатериалы» — " + currentPage.Title;
            }

            bool isLoginPage = currentPage is LoginPage;

            if (isLoginPage)
            {
                UserFioTextBlock.Text = string.Empty;
                LogoutButton.Visibility = Visibility.Collapsed;
                BackButton.Visibility = Visibility.Collapsed;
            }
            else
            {
                LogoutButton.Visibility = Visibility.Visible;

                if (Core.CurrentUser != null)
                {
                    UserFioTextBlock.Text = Core.CurrentUser.FIO.Trim();
                    LogoutButton.Content = "Выход";
                }
                else
                {
                    UserFioTextBlock.Text = "Гость";
                    LogoutButton.Content = "Войти";
                }

                BackButton.Visibility = currentPage is OrdersPage ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (MainFrame.CanGoBack)
            {
                MainFrame.GoBack();
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            if (Core.CurrentUser != null)
            {
                MessageBoxResult result = MessageBox.Show("Вы действительно хотите выйти из учетной записи?", "Подтверждение выхода",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                {
                    return;
                }
            }

            Core.CurrentUser = null;
            MainFrame.Navigate(new LoginPage());
        }
    }
}