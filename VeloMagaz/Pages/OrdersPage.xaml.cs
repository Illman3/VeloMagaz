
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Data.Entity;

namespace VeloMagaz.Pages
{
    public partial class OrdersPage : Page
    {
        private readonly VeloDriveEntities context;
        private readonly string currentFullName;
        private readonly string currentRole;

        public OrdersPage(string fullName, string roleName)
        {
            InitializeComponent();

            currentFullName = fullName;
            currentRole = roleName;

            context = Core.context;

            UserNameTextBlock.Text = currentFullName;

            AdminPanel.Visibility = currentRole == "Администратор"
                ? Visibility.Visible
                : Visibility.Collapsed;

            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                var orders = context.Orders
                    .AsNoTracking()
                    .Include("Users")
                    .Include("PickupPoints")
                    .Include("OrderStatuses")
                    .Include("OrderItems.Products")
                    .OrderByDescending(order => order.OrderDate)
                    .ToList();

                OrdersDataGrid.ItemsSource = orders;
                OrderItemsDataGrid.ItemsSource = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка загрузки заказов",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OrdersDataGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            Orders selectedOrder = OrdersDataGrid.SelectedItem as Orders;

            if (selectedOrder == null)
            {
                OrderItemsDataGrid.ItemsSource = null;
                return;
            }

            OrderItemsDataGrid.ItemsSource =
                selectedOrder.OrderItems.ToList();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            OrderEditWindow window = new OrderEditWindow();
            window.Owner = Window.GetWindow(this);

            if (window.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            Orders selectedOrder = OrdersDataGrid.SelectedItem as Orders;

            if (selectedOrder == null)
            {
                MessageBox.Show(
                    "Выберите заказ для редактирования.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            OrderEditWindow window =
                new OrderEditWindow(selectedOrder.OrderID);

            window.Owner = Window.GetWindow(this);

            if (window.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            Orders selectedOrder = OrdersDataGrid.SelectedItem as Orders;

            if (selectedOrder == null)
            {
                MessageBox.Show(
                    "Выберите заказ для удаления.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            MessageBoxResult result = MessageBox.Show(
                "Вы действительно хотите удалить заказ №" +
                selectedOrder.OrderID + "?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                Orders order = context.Orders
                    .Include("OrderItems")
                    .FirstOrDefault(
                        item => item.OrderID == selectedOrder.OrderID);

                if (order == null)
                {
                    MessageBox.Show(
                        "Заказ не найден.",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    LoadOrders();
                    return;
                }

                foreach (OrderItems item in order.OrderItems.ToList())
                {
                    context.OrderItems.Remove(item);
                }

                context.Orders.Remove(order);
                context.SaveChanges();

                MessageBox.Show(
                    "Заказ успешно удалён.",
                    "Удаление заказа",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoadOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка удаления заказа",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            context.Dispose();

            NavigationService.Navigate(
                new ProductsPage(currentFullName, currentRole));
        }
    }
}
