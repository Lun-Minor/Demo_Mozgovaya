using Demo_Mozgovaya.Helpers;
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
using System.Data.Entity;

namespace Demo_Mozgovaya.Pages
{
    
    public partial class ProductsPage : Page
    {
        private List<DiscountFilter> _discountFilters = new List<DiscountFilter>();
        private List<ProductCard> _all = new List<ProductCard>();
        private bool _ready; //Фильтры применяются только после загрузки страницы

        public ProductsPage()
        {
            InitializeComponent();

            FilterPanel.Visibility = CurrentUser.CanFilterProducts ? Visibility.Visible : Visibility.Collapsed;
            BtnAdd.Visibility = CurrentUser.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

            LoadDiscounts();

            _ready = true;
            

            Loaded += ProductsPage_Loaded;
        }

        private void ProductsPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadProducts();
            ApplyFilters();
        }

        private void LoadDiscounts()
        {
            _discountFilters.Clear();

            _discountFilters.Add(new DiscountFilter
            {
                Name = "Все скидки",
                IsSelected = true
            });

            _discountFilters.Add(new DiscountFilter
            {
                Name = "0–11,99%",
                Min = 0,
                Max = 11.99m
            });

            _discountFilters.Add(new DiscountFilter
            {
                Name = "12–18,99%",
                Min = 12,
                Max = 18.99m
            });

            _discountFilters.Add(new DiscountFilter
            {
                Name = "19% и более",
                Min = 19,
                Max = null
            });

            SupplierBox.ItemsSource = _discountFilters;
        }
        private void DiscountCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.DataContext is DiscountFilter clickedFilter)
            {
                if (clickedFilter.IsSelected)
                {
                    if (clickedFilter.Name == "Все скидки")
                    {
                        foreach (var f in _discountFilters.Where(x => x.Name != "Все скидки"))
                            f.IsSelected = false;
                    }
                    else
                    {
                        var allFilter = _discountFilters.FirstOrDefault(x => x.Name == "Все скидки");

                        if (allFilter != null)
                            allFilter.IsSelected = false;
                    }
                }
                else
                {
                    if (!_discountFilters.Any(x => x.IsSelected))
                    {
                        var allFilter = _discountFilters.FirstOrDefault(x => x.Name == "Все скидки");

                        if (allFilter != null)
                            allFilter.IsSelected = true;
                    }
                }

                SupplierBox.Items.Refresh();
                ApplyFilters();
            }
        }

        private void SupplierBox_DropDownClosed(object sender, EventArgs e)
        {
            int selectedCount = _discountFilters.Count(
                x => x.IsSelected && x.Name != "Все скидки");

            if (selectedCount == 0)
                SupplierBox.Text = "Все скидки";
            else
                SupplierBox.Text = $"Выбрано: {selectedCount}";
        }

        private void LoadProducts()
        {
            try
            {
                using (var db = Core.NewContext())
                {

                    _all = db.Product.AsNoTracking().Include(p => p.Category).Include(p => p.Manufacture).Include(p => p.Supplier)
                        .OrderBy(p => p.ID_Tovar).ToList().Select(p => new ProductCard(p)).ToList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось выполнить загрузить продукты", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }

        private void ApplyFilters()
        {
            if (!_ready) return;

            var q = _all;

            if (CurrentUser.CanFilterProducts)
            {
                string text = SearchBox.Text.Trim().ToLowerInvariant();
                if (text.Length > 0)
                {
                    q = q.Where(p => p.SearchText.Contains(text)).ToList();
                }

                var selectedDiscounts = _discountFilters.Where(x => x.IsSelected && x.Name != "Все скидки").ToList();

                if (selectedDiscounts.Count > 0)
                {
                    q = q.Where(p => selectedDiscounts.Any(d =>p.Sale >= d.Min &&(d.Max == null || p.Sale <= d.Max.Value))).ToList();
                }

                switch (SortBox.SelectedIndex)
                {
                    case 1: q = q.OrderBy(p => p.Stock).ToList(); 
                        break;
                    case 2: q = q.OrderByDescending(p => p.Stock).ToList(); 
                        break;
                    case 3: q = q.OrderBy(p => p.Price).ToList(); 
                        break;
                    case 4: q = q.OrderByDescending(p => p.Price).ToList(); 
                        break;
                    case 5:
                        q = q.OrderBy(p => p.Sale).ToList();
                        break;
                    case 6:
                        q = q.OrderByDescending(p => p.Sale).ToList();
                        break;
                }
            }

            ProductsControl.ItemsSource = q;
            EmptyText.Visibility = q.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            CountText.Text = CurrentUser.CanFilterProducts ? "Показано " + q.Count + " из " + _all.Count : "";
        }

        private void Filters_Changed(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ProductEditPage(null));
        }

        private void Card_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!CurrentUser.IsAdmin) return;

            if (sender is FrameworkElement element && element.DataContext is ProductCard card)
            {
                NavigationService.Navigate(new ProductEditPage(card.Id));
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is FrameworkElement element) || !(element.DataContext is ProductCard card))
                return;

            var answer = MessageBox.Show("Удалить товар «" + card.Name + "»?", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes) return;

            try
            {
                using (var db = Core.NewContext())
                {

                    if (db.Order_Tovar.Any(t => t.ID_Tovar == card.Id))
                    {
                        MessageBox.Show("Товар нельзя удалить: он присутствует в заказах.", "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }


                    var product = db.Product.FirstOrDefault(p => p.ID_Tovar == card.Id);
                    if (product != null)
                    {
                        db.Product.Remove(product);
                        db.SaveChanges();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось выполнить операцию:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            LoadProducts();
            ApplyFilters();

        }
    }
}