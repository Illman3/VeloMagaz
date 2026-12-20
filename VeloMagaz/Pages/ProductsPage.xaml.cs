
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Data.Entity;

namespace VeloMagaz.Pages
{
    public partial class ProductsPage : Page
    {
        private readonly VeloDriveEntities context;
        private List<Products> allProducts = new List<Products>();

        public string CurrentFullName { get; private set; }
        public string CurrentRole { get; private set; }

        public ProductsPage(string fullName = "Гость", string roleName = "Гость")
        {
            InitializeComponent();

            context = Core.context;

            CurrentFullName = fullName;
            CurrentRole = roleName;

            UserNameTextBlock.Text = CurrentFullName;

            bool canManageCatalog =
                CurrentRole == "Менеджер" ||
                CurrentRole == "Администратор";

            bool isAdministrator =
                CurrentRole == "Администратор";

            SearchPanel.Visibility = canManageCatalog
                ? Visibility.Visible
                : Visibility.Collapsed;

            OrdersButton.Visibility = canManageCatalog
                ? Visibility.Visible
                : Visibility.Collapsed;

            AdminProductPanel.Visibility = isAdministrator
                ? Visibility.Visible
                : Visibility.Collapsed;

            SearchTextBox.TextChanged += SearchTextBox_TextChanged;
            FilterDiscountComboBox.SelectionChanged += FilterDiscountComboBox_SelectionChanged;
            SortComboBox.SelectionChanged += SortComboBox_SelectionChanged;

            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                allProducts = context.Products
                    .AsNoTracking()
                    .Include("Categories")
                    .Include("Manufacturers")
                    .Include("Suppliers")
                    .Include("Units")
                    .ToList();

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка загрузки товаров",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ApplyFilters()
        {
            IEnumerable<Products> filteredProducts = allProducts;

            string searchText = SearchTextBox.Text.Trim();

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                filteredProducts = filteredProducts.Where(product =>
                    ContainsText(product.Article, searchText) ||
                    ContainsText(product.ProductName, searchText) ||
                    ContainsText(product.ProductDescription, searchText) ||
                    ContainsText(
                        product.Categories?.CategoryName,
                        searchText) ||
                    ContainsText(
                        product.Manufacturers?.ManufacturerName,
                        searchText) ||
                    ContainsText(
                        product.Suppliers?.SupplierName,
                        searchText) ||
                    ContainsText(
                        product.Units?.UnitName,
                        searchText));
            }

            int discountIndex = FilterDiscountComboBox.SelectedIndex;

            switch (discountIndex)
            {
                case 1:
                    filteredProducts = filteredProducts.Where(
                        product => product.Discount >= 0 &&
                                   product.Discount < 12);
                    break;

                case 2:
                    filteredProducts = filteredProducts.Where(
                        product => product.Discount >= 12 &&
                                   product.Discount < 19);
                    break;

                case 3:
                    filteredProducts = filteredProducts.Where(
                        product => product.Discount >= 19);
                    break;
            }

            switch (SortComboBox.SelectedIndex)
            {
                case 1:
                    filteredProducts = filteredProducts
                        .OrderBy(product => product.Price);
                    break;

                case 2:
                    filteredProducts = filteredProducts
                        .OrderByDescending(product => product.Price);
                    break;

                case 3:
                    filteredProducts = filteredProducts
                        .OrderBy(product => product.StockQuantity);
                    break;

                case 4:
                    filteredProducts = filteredProducts
                        .OrderByDescending(product => product.StockQuantity);
                    break;

                case 5:
                    filteredProducts = filteredProducts
                        .OrderBy(product => product.Discount);
                    break;

                case 6:
                    filteredProducts = filteredProducts
                        .OrderByDescending(product => product.Discount);
                    break;
            }

            ProductsItemsControl.ItemsSource = filteredProducts.ToList();
        }

        private bool ContainsText(string source, string searchText)
        {
            return !string.IsNullOrEmpty(source) &&
                   source.IndexOf(
                       searchText,
                       StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void SearchTextBox_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void FilterDiscountComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void SortComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void AddProductButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (CurrentRole != "Администратор")
            {
                return;
            }

            ProductEditWindow window = new ProductEditWindow();

            window.Owner = Window.GetWindow(this);

            if (window.ShowDialog() == true)
            {
                LoadProducts();
            }
        }

        private void ProductCard_MouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            if (CurrentRole != "Администратор")
            {
                return;
            }

            if (e.ClickCount != 2)
            {
                return;
            }

            Border card = sender as Border;

            if (card == null)
            {
                return;
            }

            Products product = card.DataContext as Products;

            if (product == null)
            {
                return;
            }

            ProductEditWindow window =
                new ProductEditWindow(product.ProductID);

            window.Owner = Window.GetWindow(this);

            if (window.ShowDialog() == true)
            {
                LoadProducts();
            }

            e.Handled = true;
        }

        private void ProductCard_Loaded(object sender, RoutedEventArgs e)
        {
            Border card = sender as Border;

            if (card == null || card.DataContext == null)
            {
                return;
            }

            Products product = card.DataContext as Products;

            if (product == null)
            {
                return;
            }

            if (product.StockQuantity == 0)
            {
                card.Background = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#D3D3D3"));
            }
            else if (product.Discount > 15)
            {
                card.Background = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#483D8B"));
            }
            else
            {
                card.Background = Brushes.White;
            }
        }

        private void ProductImage_Loaded(object sender, RoutedEventArgs e)
        {
            Image image = sender as Image;

            if (image == null)
            {
                return;
            }

            Products product = image.DataContext as Products;

            if (product == null)
            {
                return;
            }

            string imagePath = product.ImagePath;

            if (string.IsNullOrWhiteSpace(imagePath))
            {
                imagePath = "Images/picture.png";
            }

            string fullPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                imagePath.Replace('/', Path.DirectorySeparatorChar));

            if (!File.Exists(fullPath))
            {
                string fileName = Path.GetFileName(imagePath);
                string directory = Path.GetDirectoryName(fullPath);

                fullPath = Path.Combine(
                    directory,
                    fileName.Replace("JPG", "") + ".JPG");
            }

            if (!File.Exists(fullPath))
            {
                fullPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Images",
                    "picture.png");
            }

            if (!File.Exists(fullPath))
            {
                return;
            }

            BitmapImage bitmap = new BitmapImage();

            bitmap.BeginInit();
            bitmap.UriSource = new Uri(fullPath, UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();

            image.Source = bitmap;
        }

        private void ProductPrice_Loaded(object sender, RoutedEventArgs e)
        {
            StackPanel pricePanel = sender as StackPanel;

            if (pricePanel == null || pricePanel.DataContext == null)
            {
                return;
            }

            Products product = pricePanel.DataContext as Products;

            if (product == null)
            {
                return;
            }

            pricePanel.Children.Clear();

            if (product.Discount > 0)
            {
                TextBlock oldPrice = new TextBlock();

                oldPrice.Text = product.Price.ToString("N2") + " руб.";
                oldPrice.Foreground = Brushes.Red;
                oldPrice.TextDecorations = TextDecorations.Strikethrough;
                oldPrice.Margin = new Thickness(0, 0, 8, 0);
                oldPrice.VerticalAlignment = VerticalAlignment.Center;

                decimal finalPrice =
                    product.Price * (100 - product.Discount) / 100;

                TextBlock newPrice = new TextBlock();

                newPrice.Text = finalPrice.ToString("N2") + " руб.";
                newPrice.Foreground = Brushes.Black;
                newPrice.FontWeight = FontWeights.Bold;
                newPrice.VerticalAlignment = VerticalAlignment.Center;

                pricePanel.Children.Add(oldPrice);
                pricePanel.Children.Add(newPrice);
            }
            else
            {
                TextBlock price = new TextBlock();

                price.Text = product.Price.ToString("N2") + " руб.";
                price.Foreground = Brushes.Black;

                pricePanel.Children.Add(price);
            }
        }

        private void OrdersButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigationService.Navigate(
                new OrdersPage(CurrentFullName, CurrentRole));
        }

        private void ExitButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            context.Dispose();
            NavigationService.Navigate(new LoginPage());
        }
    }
}
