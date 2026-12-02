using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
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
using System.Windows.Shapes;
using IO = System.IO;
using UP02._01_Stepanets.pages;

namespace UP02._01_Stepanets.windows
{
    /// <summary>
    /// Логика взаимодействия для ProductEditWindow.xaml
    /// </summary>
    public partial class ProductEditWindow : Window
    {
        private readonly int? _productId;
        private readonly ProductsPage _parentPage;
        private Products _currentProduct;
        private string _selectedFullPath;
        private string _oldPhotoName;

        public ProductEditWindow(int? productId, ProductsPage parentPage)
        {
            InitializeComponent();
            _productId = productId;
            _parentPage = parentPage;
            ProductsPage.IsEditWindowOpen = true;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadLists();
            LoadProductData();
        }

        private void LoadLists()
        {
            CategoryComboBox.ItemsSource = Core.Context.ProductTypes.ToList();
            ManufacturerComboBox.ItemsSource = Core.Context.Manufacturers.ToList();
            SupplierComboBox.ItemsSource = Core.Context.Suppliers.ToList();
        }

        private void LoadProductData()
        {
            if (_productId == null)
            {
                Title = "Добавление товара";
                IdPanel.Visibility = Visibility.Collapsed;
                UnitTextBox.Text = "шт.";
                DiscountTextBox.Text = "0";
                QuantityTextBox.Text = "0";
                ProductPhotoImage.Source = new BitmapImage(new Uri("pack://application:,,,/images/picture.png"));
                return;
            }

            Title = "Редактирование товара";
            IdPanel.Visibility = Visibility.Visible;

            _currentProduct = Core.Context.Products.FirstOrDefault(p => p.ID == _productId.Value);

            if (_currentProduct == null)
            {
                MessageBox.Show("Не удалось найти выбранный товар в базе данных.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            IdTextBox.Text = _currentProduct.ID.ToString();
            ArticulTextBox.Text = _currentProduct.Articul?.Trim();
            NameTextBox.Text = _currentProduct.Name?.Trim();
            CategoryComboBox.SelectedValue = _currentProduct.ProductTypeId;
            ManufacturerComboBox.SelectedValue = _currentProduct.ManufacturerId;
            SupplierComboBox.SelectedValue = _currentProduct.SupplierId;
            PriceTextBox.Text = _currentProduct.Price.ToString("0.##");
            UnitTextBox.Text = _currentProduct.Unit?.Trim();
            QuantityTextBox.Text = (_currentProduct.Quantity ?? 0).ToString();
            DiscountTextBox.Text = (_currentProduct.Discount ?? 0).ToString();
            DescriptionTextBox.Text = _currentProduct.Description?.Trim();

            _oldPhotoName = _currentProduct.Photo?.Trim();

            if (string.IsNullOrEmpty(_oldPhotoName))
            {
                ProductPhotoImage.Source = new BitmapImage(new Uri("pack://application:,,,/images/picture.png"));
                return;
            }

            string cleanName = IO.Path.GetFileName(_oldPhotoName);
            string localFile = IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", cleanName);

            if (IO.File.Exists(localFile))
            {
                ProductPhotoImage.Source = LoadBitmapWithoutLock(localFile);
            }
            else
            {
                try
                {
                    ProductPhotoImage.Source = new BitmapImage(new Uri($"pack://application:,,,/images/{cleanName}"));
                }
                catch
                {
                    ProductPhotoImage.Source = new BitmapImage(new Uri("pack://application:,,,/images/picture.png"));
                }
            }
        }

        private BitmapImage LoadBitmapWithoutLock(string filePath)
        {
            BitmapImage bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(filePath, UriKind.Absolute);
            bitmap.EndInit();
            return bitmap;
        }

        private void SelectPhotoButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Выберите изображение товара",
                Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
            };

            if (dialog.ShowDialog() == true)
            {
                _selectedFullPath = dialog.FileName;
                ProductPhotoImage.Source = LoadBitmapWithoutLock(_selectedFullPath);
            }
        }

        // Масштабирование фото до 300x200 пикселей и сохранение в папку images приложения
        private string SaveResizedPhoto(string sourceFilePath)
        {
            string imagesDir = IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");
            IO.Directory.CreateDirectory(imagesDir);

            // Имя файла из текущей даты и времени, чтобы названия не повторялись
            string newFileName = DateTime.Now.ToString("yyyyMMddHHmmss") + ".jpg";
            string destPath = IO.Path.Combine(imagesDir, newFileName);

            // Загружаем и сразу сжимаем картинку до 300x200
            BitmapImage bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(sourceFilePath);
            bitmap.DecodePixelWidth = 300;
            bitmap.DecodePixelHeight = 200;
            bitmap.EndInit();

            // Сохраняем в папку images
            JpegBitmapEncoder encoder = new JpegBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using (IO.FileStream stream = new IO.FileStream(destPath, IO.FileMode.Create))
            {
                encoder.Save(stream);
            }

            return newFileName;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string articul = ArticulTextBox.Text.Trim();
            string name = NameTextBox.Text.Trim();
            string unit = UnitTextBox.Text.Trim();
            string description = DescriptionTextBox.Text.Trim();

            if (string.IsNullOrEmpty(articul) ||
                string.IsNullOrEmpty(name) ||
                string.IsNullOrEmpty(unit) ||
                CategoryComboBox.SelectedValue == null ||
                ManufacturerComboBox.SelectedValue == null ||
                SupplierComboBox.SelectedValue == null)
            {
                MessageBox.Show("Заполните все поля.", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string priceInput = PriceTextBox.Text.Trim().Replace(',', '.');
            if (!decimal.TryParse(priceInput, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price) || price < 0)
            {
                MessageBox.Show("Укажите корректную неотрицательную цену товара (например: 15990.50).", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(QuantityTextBox.Text.Trim(), out int quantity) || quantity < 0)
            {
                MessageBox.Show("Количество товара на складе должно быть целым неотрицательным числом.", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int discount = 0;
            if (!string.IsNullOrWhiteSpace(DiscountTextBox.Text))
            {
                if (!int.TryParse(DiscountTextBox.Text.Trim(), out discount) || discount < 0 || discount > 100)
                {
                    MessageBox.Show("Действующая скидка должна быть целым числом от 0 до 100.", "Ошибка валидации",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            try
            {
                if (_productId == null)
                {
                    _currentProduct = new Products();
                    Core.Context.Products.Add(_currentProduct);
                }

                _currentProduct.Articul = articul;
                _currentProduct.Name = name;
                _currentProduct.ProductTypeId = (int)CategoryComboBox.SelectedValue;
                _currentProduct.ManufacturerId = (int)ManufacturerComboBox.SelectedValue;
                _currentProduct.SupplierId = (int)SupplierComboBox.SelectedValue;
                _currentProduct.Price = Math.Round(price, 2);
                _currentProduct.Unit = unit;
                _currentProduct.Quantity = quantity;
                _currentProduct.Discount = discount;
                _currentProduct.Description = description;

                // Сохранение нового фото (300x200) и удаление старого из папки приложения
                if (!string.IsNullOrEmpty(_selectedFullPath))
                {
                    string savedFileName = SaveResizedPhoto(_selectedFullPath);
                    _currentProduct.Photo = savedFileName;

                    if (!string.IsNullOrEmpty(_oldPhotoName))
                    {
                        string cleanOldName = IO.Path.GetFileName(_oldPhotoName);
                        string oldFilePath = IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", cleanOldName);

                        if (IO.File.Exists(oldFilePath) && !cleanOldName.Equals("picture.png", StringComparison.OrdinalIgnoreCase))
                        {
                            IO.File.Delete(oldFilePath);
                        }
                    }
                }

                Core.Context.SaveChanges();

                MessageBox.Show("Данные товара успешно сохранены.", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                _parentPage?.LoadProducts();
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении товара: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            ProductsPage.IsEditWindowOpen = false;
        }
    }
}