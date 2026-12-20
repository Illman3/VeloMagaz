
using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Data.Entity;
using Microsoft.Win32;

namespace VeloMagaz.Pages
{
    public partial class ProductEditWindow : Window
    {
        private readonly VeloDriveEntities context;
        private readonly int? productID;
        private string selectedImagePath;
        private string oldImagePath;

        public ProductEditWindow()
        {
            InitializeComponent();

            context = Core.context;

            LoadReferenceData();

            WindowTitleTextBlock.Text = "Добавление товара";

            oldImagePath = "Images/picture.png";
            LoadProductImage(oldImagePath);
        }

        public ProductEditWindow(int id)
        {
            InitializeComponent();

            context = Core.context;
            productID = id;

            LoadReferenceData();
            LoadProduct();
        }

        private void LoadReferenceData()
        {
            try
            {
                CategoryComboBox.ItemsSource = context.Categories
                    .OrderBy(category => category.CategoryName)
                    .ToList();

                ManufacturerComboBox.ItemsSource = context.Manufacturers
                    .OrderBy(manufacturer => manufacturer.ManufacturerName)
                    .ToList();

                SupplierComboBox.ItemsSource = context.Suppliers
                    .OrderBy(supplier => supplier.SupplierName)
                    .ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка загрузки справочников",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void LoadProduct()
        {
            try
            {
                Products product = context.Products
                    .FirstOrDefault(item => item.ProductID == productID.Value);

                if (product == null)
                {
                    MessageBox.Show(
                        "Товар не найден.",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    Close();
                    return;
                }

                WindowTitleTextBlock.Text =
                    "Редактирование товара №" + product.ProductID;

                ArticleTextBox.Text = product.Article;
                ProductNameTextBox.Text = product.ProductName;
                ProductDescriptionTextBox.Text = product.ProductDescription;
                PriceTextBox.Text = product.Price.ToString(CultureInfo.CurrentCulture);
                StockQuantityTextBox.Text = product.StockQuantity.ToString();
                DiscountTextBox.Text = product.Discount.ToString(CultureInfo.CurrentCulture);

                CategoryComboBox.SelectedValue = product.CategoryID;
                ManufacturerComboBox.SelectedValue = product.ManufacturerID;
                SupplierComboBox.SelectedValue = product.SupplierID;

                oldImagePath = product.ImagePath;

                if (string.IsNullOrWhiteSpace(oldImagePath))
                {
                    oldImagePath = "Images/picture.png";
                }

                LoadProductImage(oldImagePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка загрузки товара",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Close();
            }
        }

        private void LoadProductImage(string imagePath)
        {
            string fullPath = ResolveImagePath(imagePath);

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

            ProductImage.Source = bitmap;
            SelectedImageTextBlock.Text = Path.GetFileName(fullPath);
        }

        private string ResolveImagePath(string imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath))
            {
                imagePath = "Images/picture.png";
            }

            string fullPath = Path.IsPathRooted(imagePath)
                ? imagePath
                : Path.Combine(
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

            return fullPath;
        }

        private void BrowseImageButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();

            dialog.Filter =
                "Изображения|*.jpg;*.jpeg;*.png;*.bmp";

            dialog.Title = "Выберите фотографию товара";

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                BitmapImage bitmap = new BitmapImage();

                bitmap.BeginInit();
                bitmap.UriSource = new Uri(dialog.FileName);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();

                ProductImage.Source = bitmap;
                selectedImagePath = dialog.FileName;

                SelectedImageTextBlock.Text =
                    Path.GetFileName(selectedImagePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка загрузки фотографии",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private BitmapSource CreateResizedImage(string filePath)
        {
            BitmapDecoder decoder = BitmapDecoder.Create(
                new Uri(filePath, UriKind.Absolute),
                BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);

            BitmapFrame frame = decoder.Frames[0];

            double scale = Math.Min(
                300.0 / frame.PixelWidth,
                200.0 / frame.PixelHeight);

            scale = Math.Min(scale, 1.0);

            if (scale < 1.0)
            {
                TransformedBitmap transformed = new TransformedBitmap(
                    frame,
                    new ScaleTransform(scale, scale));

                return transformed;
            }

            return frame;
        }

        private void SaveProductImage(Products product)
        {
            if (string.IsNullOrWhiteSpace(selectedImagePath))
            {
                return;
            }

            string imagesDirectory = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Images");

            Directory.CreateDirectory(imagesDirectory);

            string fileName =
                "product_" + product.ProductID +
                "_" + DateTime.Now.Ticks + ".jpg";

            string fullPath = Path.Combine(
                imagesDirectory,
                fileName);

            BitmapSource resizedImage =
                CreateResizedImage(selectedImagePath);

            JpegBitmapEncoder encoder = new JpegBitmapEncoder();

            encoder.QualityLevel = 90;
            encoder.Frames.Add(BitmapFrame.Create(resizedImage));

            using (FileStream stream = new FileStream(
                fullPath,
                FileMode.Create,
                FileAccess.Write))
            {
                encoder.Save(stream);
            }

            product.ImagePath = "Images/" + fileName;
        }

        private bool TryParseDecimal(string value, out decimal result)
        {
            return decimal.TryParse(
                       value,
                       NumberStyles.Number,
                       CultureInfo.CurrentCulture,
                       out result) ||
                   decimal.TryParse(
                       value,
                       NumberStyles.Number,
                       CultureInfo.InvariantCulture,
                       out result);
        }

        private void SaveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            string article = ArticleTextBox.Text.Trim();
            string productName = ProductNameTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(article) ||
                string.IsNullOrWhiteSpace(productName))
            {
                MessageBox.Show(
                    "Заполните артикул и наименование товара.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (CategoryComboBox.SelectedValue == null ||
                ManufacturerComboBox.SelectedValue == null ||
                SupplierComboBox.SelectedValue == null)
            {
                MessageBox.Show(
                    "Выберите категорию, производителя и поставщика.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            decimal price;
            decimal discount;
            int stockQuantity;

            if (!TryParseDecimal(PriceTextBox.Text, out price) ||
                price < 0)
            {
                MessageBox.Show(
                    "Введите корректную неотрицательную цену.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (!int.TryParse(
                StockQuantityTextBox.Text,
                out stockQuantity) ||
                stockQuantity < 0)
            {
                MessageBox.Show(
                    "Введите корректное неотрицательное количество товара.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (!TryParseDecimal(DiscountTextBox.Text, out discount) ||
                discount < 0 ||
                discount > 100)
            {
                MessageBox.Show(
                    "Скидка должна быть в диапазоне от 0 до 100.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (!string.IsNullOrWhiteSpace(selectedImagePath))
            {
                try
                {
                    CreateResizedImage(selectedImagePath);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        ex.Message,
                        "Ошибка фотографии",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    return;
                }
            }

            try
            {
                bool isNewProduct = !productID.HasValue;

                Products product;

                if (isNewProduct)
                {
                    bool articleExists = context.Products
                        .Any(item => item.Article == article);

                    if (articleExists)
                    {
                        MessageBox.Show(
                            "Товар с таким артикулом уже существует.",
                            "Проверка данных",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);

                        return;
                    }

                    var defaultUnit = context.Units
                        .OrderBy(unit => unit.UnitName)
                        .FirstOrDefault();

                    if (defaultUnit == null)
                    {
                        MessageBox.Show(
                            "В справочнике нет единиц измерения.",
                            "Ошибка сохранения товара",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        return;
                    }

                    product = new Products();

                    product.ImagePath = "Images/picture.png";
                    product.UnitID = defaultUnit.UnitID;

                    context.Products.Add(product);
                }
                else
                {
                    product = context.Products
                        .FirstOrDefault(
                            item => item.ProductID == productID.Value);

                    if (product == null)
                    {
                        MessageBox.Show(
                            "Товар не найден.",
                            "Ошибка",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        return;
                    }

                    bool articleExists = context.Products.Any(
                        item => item.Article == article &&
                                item.ProductID != product.ProductID);

                    if (articleExists)
                    {
                        MessageBox.Show(
                            "Товар с таким артикулом уже существует.",
                            "Проверка данных",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);

                        return;
                    }
                }

                product.Article = article;
                product.ProductName = productName;
                product.ProductDescription =
                    ProductDescriptionTextBox.Text.Trim();

                product.CategoryID =
                    (int)CategoryComboBox.SelectedValue;

                product.ManufacturerID =
                    (int)ManufacturerComboBox.SelectedValue;

                product.SupplierID =
                    (int)SupplierComboBox.SelectedValue;

                product.Price = price;
                product.StockQuantity = stockQuantity;
                product.Discount = discount;

                context.SaveChanges();

                string previousImagePath = oldImagePath;

                if (!string.IsNullOrWhiteSpace(selectedImagePath))
                {
                    SaveProductImage(product);
                    context.SaveChanges();

                    DeleteOldImage(previousImagePath, product.ImagePath);
                }

                MessageBox.Show(
                    isNewProduct
                        ? "Товар успешно добавлен."
                        : "Изменения товара успешно сохранены.",
                    "Сохранение товара",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка сохранения товара",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void DeleteOldImage(
            string previousImagePath,
            string currentImagePath)
        {
            if (string.IsNullOrWhiteSpace(previousImagePath) ||
                previousImagePath == "Images/picture.png" ||
                previousImagePath == currentImagePath)
            {
                return;
            }

            try
            {
                bool imageIsUsed = context.Products.Any(
                    product => product.ImagePath == previousImagePath);

                if (imageIsUsed)
                {
                    return;
                }

                string fullPath = ResolveImagePath(previousImagePath);

                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }
            catch
            {
            }
        }

        private void CancelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult = false;
        }

        protected override void OnClosed(EventArgs e)
        {
            context.Dispose();
            base.OnClosed(e);
        }
    }
}
