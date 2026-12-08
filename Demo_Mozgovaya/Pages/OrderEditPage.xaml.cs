
using Demo_Mozgovaya.Helpers;
using System;
using System.Linq;
using System.Data.Entity;
using System.Windows;
using System.Windows.Controls;

namespace Demo_Mozgovaya.Pages
{
    public partial class OrderEditPage : Page
    {
        private readonly int? _orderId;

        public OrderEditPage(int? orderId)
        {
            InitializeComponent();

            _orderId = orderId;

            Title = orderId.HasValue ? "Редактирование заказа" : "Добавление заказа";

            HeaderText.Text = Title;

            try
            {
                using (var db = Core.NewContext())
                {
                    var pvzs = db.PVZ.OrderBy(p => p.ID_PVZ).ToList();

                    var statuses = db.Status.OrderBy(s => s.ID_Status).ToList();

                    PvzBox.ItemsSource = pvzs;
                    StatusBox.ItemsSource = statuses;

                    if (orderId.HasValue)
                    {
                        var order = db.Order.Find(orderId.Value);

                        if (order == null)
                        {
                            MessageBox.Show("Заказ не найден в базе данных.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);

                            Loaded += (s, e) =>
                            {
                                if (NavigationService != null && NavigationService.CanGoBack)
                                {
                                    NavigationService.GoBack();
                                }
                            };

                            return;
                        }

                        OrderDatePicker.SelectedDate = order.Date_order;
                        DeliveryDatePicker.SelectedDate = order.Date_delivery;

                        PvzBox.SelectedItem = pvzs.FirstOrDefault(p => p.ID_PVZ == order.ID_PVZ);

                        StatusBox.SelectedItem = statuses.FirstOrDefault( s => s.ID_Status == order.ID_Status);

                        var articuls = db.Order_Tovar .Where(t => t.ID_Order == orderId.Value).Include(t => t.Product).Where(t => t.Product != null).Select(t => t.Product.Articul).ToList();
                        ArticulBox.Text = string.Join(", ", articuls);
                    }
                    else
                    {
                        OrderDatePicker.SelectedDate = DateTime.Today;

                        if (statuses.Count > 0) StatusBox.SelectedIndex = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show( "Не удалось загрузить заказ:","Ошибка",MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService != null && NavigationService.CanGoBack)
            {
                NavigationService.GoBack();
            }
           
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ArticulBox.Text))
            {
                MessageBox.Show("Укажите артикул товара.");
                return;
            }

            if (!OrderDatePicker.SelectedDate.HasValue || !DeliveryDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Укажите даты заказа и выдачи.");
                return;
            }

            if (DeliveryDatePicker.SelectedDate.Value < OrderDatePicker.SelectedDate.Value)
            {
                MessageBox.Show( "Дата выдачи не может быть раньше даты заказа.");
                return;
            }

            if (PvzBox.SelectedItem == null || StatusBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите статус заказа и пункт выдачи.");
                return;
            }

            try
            {
                using (var db = Core.NewContext())
                {
                    var articuls = ArticulBox.Text.Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(a => a.Trim())
                        .Where(a => !string.IsNullOrWhiteSpace(a)).Distinct().ToList();

                    var products = db.Product.Where(p => articuls.Contains(p.Articul)).ToList();

                    if (products.Count != articuls.Count)
                    {
                        var found = products.Select(p => p.Articul).ToList();

                        var missing = articuls.Except(found).ToList();

                        MessageBox.Show("Не найдены артикулы: " + string.Join(", ", missing));

                        return;
                    }

                    Order order;

                    if (_orderId.HasValue)
                    {
                        order = db.Order.Find(_orderId.Value);

                        if (order == null)
                        {
                            MessageBox.Show("Заказ не найден.");
                            return;
                        }

                   
                        var oldLines = db.Order_Tovar.Where(t => t.ID_Order == _orderId.Value).ToList();

                        foreach (var line in oldLines)
                        {
                            db.Order_Tovar.Remove(line);
                        }
                    }
                    else
                    {
                        order = new Order();
                        db.Order.Add(order);
                    }

                    
                    order.Date_order = OrderDatePicker.SelectedDate.Value;

                    order.Date_delivery = DeliveryDatePicker.SelectedDate.Value;

                    order.ID_PVZ = ((PVZ)PvzBox.SelectedItem).ID_PVZ;

                    order.ID_Status =((Status)StatusBox.SelectedItem).ID_Status;

                    
                    foreach (var product in products)
                    {
                        db.Order_Tovar.Add(new Order_Tovar
                        {
                            Order = order,
                            ID_Tovar = product.ID_Tovar,
                            Quantity = 1
                        });
                    }

                    db.SaveChanges();
                }

                MessageBox.Show(_orderId.HasValue? "Заказ успешно изменён!" : "Заказ успешно добавлен!", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);

                if (NavigationService != null && NavigationService.CanGoBack)
                {
                    NavigationService.GoBack();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show( "Не удалось сохранить заказ:\n" + ex.Message, "Ошибка",  MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
