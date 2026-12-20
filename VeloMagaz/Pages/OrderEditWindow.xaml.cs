
using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Data.Entity;

namespace VeloMagaz.Pages
{
    public partial class OrderEditWindow : Window
    {
        private readonly VeloDriveEntities context;
        private readonly int? orderID;

        public List<Products> AvailableProducts { get; private set; }

        public ObservableCollection<OrderItemRow> OrderItems { get; private set; }

        public OrderEditWindow()
        {
            InitializeComponent();

            context = Core.context;
            AvailableProducts = new List<Products>();
            OrderItems = new ObservableCollection<OrderItemRow>();

            OrderItemsGrid.ItemsSource = OrderItems;

            LoadReferenceData();

            DataContext = this;

            OrderDatePicker.SelectedDate = DateTime.Today;
            WindowTitleTextBlock.Text = "Добавление заказа";
        }

        public OrderEditWindow(int id)
        {
            InitializeComponent();

            context = Core.context;
            orderID = id;
            AvailableProducts = new List<Products>();
            OrderItems = new ObservableCollection<OrderItemRow>();

            OrderItemsGrid.ItemsSource = OrderItems;

            LoadReferenceData();

            DataContext = this;

            LoadOrder();
        }

        private void LoadReferenceData()
        {
            try
            {
                UsersComboBox.ItemsSource = context.Users
                    .Where(user => user.RoleID == 3)
                    .OrderBy(user => user.FullName)
                    .ToList();

                PickupPointsComboBox.ItemsSource = context.PickupPoints
                    .OrderBy(point => point.Address)
                    .ToList();

                StatusesComboBox.ItemsSource = context.OrderStatuses
                    .OrderBy(status => status.StatusName)
                    .ToList();

                AvailableProducts = context.Products
                    .OrderBy(product => product.ProductName)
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

        private void LoadOrder()
        {
            try
            {
                Orders order = context.Orders
                    .Include("OrderItems")
                    .FirstOrDefault(item => item.OrderID == orderID.Value);

                if (order == null)
                {
                    MessageBox.Show(
                        "Заказ не найден.",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    Close();
                    return;
                }

                WindowTitleTextBlock.Text =
                    "Редактирование заказа №" + order.OrderID;

                UsersComboBox.SelectedValue = order.CustomerUserID;
                PickupPointsComboBox.SelectedValue = order.PickupPointID;
                StatusesComboBox.SelectedValue = order.StatusID;

                PickupCodeTextBox.Text = order.PickupCode;
                OrderDatePicker.SelectedDate = order.OrderDate;
                DeliveryDatePicker.SelectedDate = order.DeliveryDate;

                foreach (OrderItems item in order.OrderItems)
                {
                    Products product = AvailableProducts
                        .FirstOrDefault(
                            available => available.ProductID == item.ProductID);

                    OrderItems.Add(new OrderItemRow
                    {
                        SelectedProduct = product,
                        Quantity = item.Quantity
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка загрузки заказа",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Close();
            }
        }

        private void AddProductButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            OrderItems.Add(new OrderItemRow
            {
                Quantity = 1
            });
        }

        private void RemoveProductButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            OrderItemRow selectedItem =
                OrderItemsGrid.SelectedItem as OrderItemRow;

            if (selectedItem == null)
            {
                MessageBox.Show(
                    "Выберите товар для удаления.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            OrderItems.Remove(selectedItem);
        }

        private void SaveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            OrderItemsGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            OrderItemsGrid.CommitEdit(DataGridEditingUnit.Row, true);

            if (UsersComboBox.SelectedValue == null)
            {
                MessageBox.Show(
                    "Выберите покупателя.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (PickupPointsComboBox.SelectedValue == null)
            {
                MessageBox.Show(
                    "Выберите пункт выдачи.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (StatusesComboBox.SelectedValue == null)
            {
                MessageBox.Show(
                    "Выберите статус заказа.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (OrderDatePicker.SelectedDate == null)
            {
                MessageBox.Show(
                    "Укажите дату заказа.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (string.IsNullOrWhiteSpace(PickupCodeTextBox.Text))
            {
                MessageBox.Show(
                    "Введите код получения.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (OrderItems.Count == 0)
            {
                MessageBox.Show(
                    "Добавьте хотя бы один товар в заказ.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (OrderItems.Any(item =>
                item.SelectedProduct == null || item.Quantity <= 0))
            {
                MessageBox.Show(
                    "Выберите товар и укажите количество больше нуля для каждой строки.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (DeliveryDatePicker.SelectedDate.HasValue &&
                DeliveryDatePicker.SelectedDate.Value <
                OrderDatePicker.SelectedDate.Value)
            {
                MessageBox.Show(
                    "Дата выдачи не может быть раньше даты заказа.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                Orders order;

                if (orderID.HasValue)
                {
                    order = context.Orders
                        .Include("OrderItems")
                        .FirstOrDefault(
                            item => item.OrderID == orderID.Value);

                    if (order == null)
                    {
                        MessageBox.Show(
                            "Заказ не найден.",
                            "Ошибка",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        return;
                    }

                    foreach (OrderItems item in order.OrderItems.ToList())
                    {
                        context.OrderItems.Remove(item);
                    }
                }
                else
                {
                    order = new Orders();
                    context.Orders.Add(order);
                }

                order.CustomerUserID = (int)UsersComboBox.SelectedValue;
                order.PickupPointID = (int)PickupPointsComboBox.SelectedValue;
                order.StatusID = (int)StatusesComboBox.SelectedValue;
                order.PickupCode = PickupCodeTextBox.Text.Trim();
                order.OrderDate = OrderDatePicker.SelectedDate;
                order.DeliveryDate = DeliveryDatePicker.SelectedDate;

                context.SaveChanges();

                foreach (OrderItemRow item in OrderItems)
                {
                    context.OrderItems.Add(new OrderItems
                    {
                        OrderID = order.OrderID,
                        ProductID = item.SelectedProduct.ProductID,
                        Quantity = item.Quantity
                    });
                }

                context.SaveChanges();

                MessageBox.Show(
                    "Заказ успешно сохранён.",
                    "Сохранение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка сохранения заказа",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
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

    public class OrderItemRow
    {
        public Products SelectedProduct { get; set; }

        public int Quantity { get; set; }
    }
}
