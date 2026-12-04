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
using IO = System.IO;


namespace UP02._01_Stepanets.pages
{
    /// <summary>
    /// Логика взаимодействия для ProductsPage.xaml
    /// </summary>
    public partial class ProductsPage : Page
    {
        public static bool IsEditWindowOpen { get; set; }

        public ProductsPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            ConfigureRoleAccess();
            LoadManufacturersFilter();
            LoadProducts();
        }

        private void LoadManufacturersFilter()
        {
            var manufacturers = new List<Manufacturers>
            {
                new Manufacturers { ID = 0, Name = "Все производители" }
            };
            manufacturers.AddRange(Core.Context.Manufacturers.ToList());

            ManufacturerFilterComboBox.ItemsSource = manufacturers;
            ManufacturerFilterComboBox.SelectedIndex = 0;
        }

        private void ConfigureRoleAccess()
        {
            FilterPanel.Visibility = Visibility.Collapsed;
            OrdersButton.Visibility = Visibility.Collapsed;
            AddProductButton.Visibility = Visibility.Collapsed;
            DeleteProductButton.Visibility = Visibility.Collapsed;

            if (Core.CurrentUser == null)
            {
                return;
            }

            if (Core.CurrentUser.RoleId == 1)
            {
                FilterPanel.Visibility = Visibility.Visible;
                OrdersButton.Visibility = Visibility.Visible;
                AddProductButton.Visibility = Visibility.Visible;
                DeleteProductButton.Visibility = Visibility.Visible;
            }
            else if (Core.CurrentUser.RoleId == 2)
            {
                FilterPanel.Visibility = Visibility.Visible;
                OrdersButton.Visibility = Visibility.Visible;
            }
        }

        /// <summary>
        /// Загружает список товаров из базы данных с применением поиска по всем текстовым полям, сортировки и фильтрации по производителю.
        /// </summary>
        public void LoadProducts()
        {
            if (ProductsListView == null)
            {
                return;
            }

            try
            {
                IEnumerable<Products> query = Core.Context.Products.ToList();

                string searchText = SearchTextBox != null ? SearchTextBox.Text.Trim().ToLower() : string.Empty;

                if (!string.IsNullOrEmpty(searchText) && FilterPanel.Visibility == Visibility.Visible)
                {
                    string[] words = searchText.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                    query = query.Where(p => words.All(word =>
                        (p.Name != null && p.Name.ToLower().Contains(word)) ||
                        (p.Articul != null && p.Articul.ToLower().Contains(word)) ||
                        (p.Description != null && p.Description.ToLower().Contains(word)) ||
                        (p.Unit != null && p.Unit.ToLower().Contains(word)) ||
                        (p.ProductTypes != null && p.ProductTypes.Name.ToLower().Contains(word)) ||
                        (p.Manufacturers != null && p.Manufacturers.Name.ToLower().Contains(word)) ||
                        (p.Suppliers != null && p.Suppliers.Name.ToLower().Contains(word))));
                }

                if (SortComboBox != null && FilterPanel.Visibility == Visibility.Visible)
                {
                    switch (SortComboBox.SelectedIndex)
                    {
                        case 1:
                            query = query.OrderBy(p => p.Price);
                            break;
                        case 2:
                            query = query.OrderByDescending(p => p.Price);
                            break;
                        case 3:
                            query = query.OrderBy(p => p.Quantity ?? 0);
                            break;
                        case 4:
                            query = query.OrderByDescending(p => p.Quantity ?? 0);
                            break;
                        case 5:
                            query = query.OrderBy(p => p.Discount ?? 0);
                            break;
                        case 6:
                            query = query.OrderByDescending(p => p.Discount ?? 0);
                            break;
                    }
                }

                if (ManufacturerFilterComboBox != null && FilterPanel.Visibility == Visibility.Visible)
                {
                    if (ManufacturerFilterComboBox.SelectedValue is int selectedManufacturerId && selectedManufacturerId != 0)
                    {
                        query = query.Where(p => p.ManufacturerId == selectedManufacturerId);
                    }
                }

                ProductsListView.ItemsSource = query.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке списка товаров: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CardBorder_Loaded(object sender, RoutedEventArgs e)
        {
            Border border = sender as Border;
            Products product = border?.DataContext as Products;

            if (product == null)
            {
                return;
            }

            if ((product.Quantity ?? 0) <= 0)
            {
                border.Background = Brushes.LightBlue;
            }
            else if ((product.Discount ?? 0) > 12)
            {
                border.Background = (Brush)FindResource("DiscountBg");
            }
            else
            {
                border.Background = Brushes.White;
            }
        }

        private void PricePanel_Loaded(object sender, RoutedEventArgs e)
        {
            StackPanel panel = sender as StackPanel;
            Products product = panel?.DataContext as Products;

            if (product == null)
            {
                return;
            }

            TextBlock oldPriceText = panel.Children[1] as TextBlock;
            TextBlock finalPriceText = panel.Children[2] as TextBlock;

            int discount = product.Discount ?? 0;

            if (discount > 0)
            {
                decimal finalPrice = Math.Round(product.Price * (100 - discount) / 100m, 2);

                oldPriceText.Text = $"{product.Price:N2} руб.";
                oldPriceText.Visibility = Visibility.Visible;

                finalPriceText.Text = $"{finalPrice:N2} руб.";
            }
            else
            {
                oldPriceText.Visibility = Visibility.Collapsed;
                finalPriceText.Text = $"{product.Price:N2} руб.";
            }
        }
        /// <summary>
        /// Загружает изображение товара в элемент интерфейса при отображении карточки в списке.
        /// </summary>
        /// <remarks>
        /// <para>Метод извлекает имя файла фотографии из объекта <see cref="Products"/>, связанного через <c>DataContext</c>.</para>
        /// <para>Сначала выполняется поиск файла в локальной директории приложения <c>images</c> с загрузкой в память (<see cref="BitmapCacheOption.OnLoad"/>) для предотвращения блокировки файла на диске, затем — во встроенных ресурсах сборки, а при отсутствии изображения подставляется стандартная заглушка <c>picture.png</c>.</para>
        /// </remarks>
        /// <param name="sender">Элемент управления <see cref="Image"/>, в который устанавливается изображение товара.</param>
        /// <param name="e">Аргументы события загрузки элемента интерфейса.</param>
        private void ProductImage_Loaded(object sender, RoutedEventArgs e)
        {
            Image image = sender as Image;
            Products product = image?.DataContext as Products;

            if (image == null)
            {
                return;
            }

            string fileName = product?.Photo?.Trim();

            if (string.IsNullOrEmpty(fileName))
            {
                image.Source = new BitmapImage(new Uri("pack://application:,,,/images/picture.png"));
                return;
            }

            string cleanName = IO.Path.GetFileName(fileName);
            string localFile = IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", cleanName);

            if (IO.File.Exists(localFile))
            {
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(localFile);
                bitmap.EndInit();
                image.Source = bitmap;
                return;
            }

            try
            {
                image.Source = new BitmapImage(new Uri($"pack://application:,,,/images/{cleanName}"));
            }
            catch
            {
                image.Source = new BitmapImage(new Uri("pack://application:,,,/images/picture.png"));
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadProducts();
        }

        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadProducts();
        }

        private void ManufacturerFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadProducts();
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new OrdersPage());
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (IsEditWindowOpen)
            {
                MessageBox.Show("Окно добавления или редактирования товара уже открыто.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            windows.ProductEditWindow editWindow = new windows.ProductEditWindow(null, this);
            editWindow.Show();
        }

        private void ProductsListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 1)
            {
                return;
            }

            Products selectedProduct = ProductsListView.SelectedItem as Products;

            if (selectedProduct == null)
            {
                return;
            }

            if (IsEditWindowOpen)
            {
                MessageBox.Show("Окно добавления или редактирования товара уже открыто.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            windows.ProductEditWindow editWindow = new windows.ProductEditWindow(selectedProduct.ID, this);
            editWindow.Show();
        }

        /// <summary>
        /// Удаляет выбранный товар из базы данных и его файл изображения из папки приложения после проверки наличия товара в заказах.
        /// </summary>
        /// <remarks>
        /// <para>Перед удалением метод проверяет, выбран ли элемент в <c>ProductsListView</c> и отсутствует ли товар в таблице <c>OrderProducts</c> (оформленных заказах).</para>
        /// <para>После подтверждения пользователем запись удаляется из контекста базы данных, а привязанный файл изображения удаляется с диска из директории <c>images</c>, если он не является системной заглушкой <c>picture.png</c>.</para>
        /// </remarks>
        /// <param name="sender">Кнопка «Удалить товар», инициировавшая событие.</param>
        /// <param name="e">Аргументы события нажатия кнопки.</param>
        private void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            Products selectedProduct = ProductsListView.SelectedItem as Products;

            if (selectedProduct == null)
            {
                MessageBox.Show("Выберите товар из списка для удаления.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool isUsedInOrders = Core.Context.OrderProducts.Any(op => op.ProductId == selectedProduct.ID);

            if (isUsedInOrders)
            {
                MessageBox.Show("Невозможно удалить выбранный товар, так как он присутствует в оформленных заказах.", "Ошибка удаления",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBoxResult result = MessageBox.Show($"Вы действительно хотите удалить товар «{selectedProduct.Name.Trim()}»?", "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                Products productToDelete = Core.Context.Products.FirstOrDefault(p => p.ID == selectedProduct.ID);

                if (productToDelete != null)
                {
                    string photoName = productToDelete.Photo?.Trim();

                    Core.Context.Products.Remove(productToDelete);
                    Core.Context.SaveChanges();

                    // Удаляем файл фото из папки приложения, если он там хранился
                    if (!string.IsNullOrEmpty(photoName))
                    {
                        string cleanName = IO.Path.GetFileName(photoName);
                        string imagePath = IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", cleanName);

                        if (IO.File.Exists(imagePath) && !cleanName.Equals("picture.png", StringComparison.OrdinalIgnoreCase))
                        {
                            IO.File.Delete(imagePath);
                        }
                    }

                    MessageBox.Show("Товар успешно удален.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadProducts();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении товара: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}