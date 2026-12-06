
using Demo_Mozgovaya.Helpers;
using System;
using System.Linq;
using System.Data.Entity;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Demo_Mozgovaya.Pages
{
    public partial class OrdersPage : Page
    {
        public OrdersPage()
        {
            InitializeComponent();

            BtnAdd.Visibility = CurrentUser.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            try
            {
                using (var db = Core.NewContext())
                {
                    var orders = db.Order.AsNoTracking().Include(o => o.Status).Include(o => o.PVZ).Include(o => o.User).OrderBy(o => o.ID_Order).ToList();
                    var lines = db.Order_Tovar.AsNoTracking().Include(t => t.Product).ToList().ToLookup(t => t.ID_Order);

                    var cards = orders.Select(o => new OrderCard(o, lines[o.ID_Order])).ToList();

                    OrdersControl.ItemsSource = cards;

                    EmptyText.Visibility = cards.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                    CountText.Text = "Заказов: " + cards.Count;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить заказы","Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new OrderEditPage(null));
        }

        private void Card_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!CurrentUser.IsAdmin)
                return;

            if (sender is FrameworkElement element && element.DataContext is OrderCard card)
            {
                if (NavigationService != null)
                {
                    NavigationService.Navigate(new OrderEditPage(card.Id));
                }
            }
        }
        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
         

            if (!(sender is FrameworkElement element) ||!(element.DataContext is OrderCard card))
            {
                return;
            }

            if (MessageBox.Show( "Удалить " + card.Title.ToLowerInvariant() + "?", "Подтверждение удаления", MessageBoxButton.YesNo,  MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using (var db = Core.NewContext())
                {
                    var order = db.Order.Find(card.Id);

                    if (order != null)
                    {
                        var orderLines = db.Order_Tovar.Where(t => t.ID_Order == card.Id).ToList();

                        foreach (var line in orderLines)
                        {
                            db.Order_Tovar.Remove(line);
                        }

                        db.Order.Remove(order);
                        db.SaveChanges();

                        MessageBox.Show( "Заказ успешно удалён!", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                   
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show( "Не удалось удалить заказ:\n",  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            LoadData();
        }
    }
}
