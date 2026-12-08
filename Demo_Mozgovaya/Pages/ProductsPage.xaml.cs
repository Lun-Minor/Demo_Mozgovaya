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
        private List<SupplierFilter> _supplierFilters = new List<SupplierFilter>();
        private List<ProductCard> _all = new List<ProductCard>();
        private bool _ready; //Фильтры применяются только после загрузки страницы

        public ProductsPage()
        {
            InitializeComponent();

            FilterPanel.Visibility = CurrentUser.CanFilterProducts ? Visibility.Visible : Visibility.Collapsed;
            BtnAdd.Visibility = CurrentUser.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

            LoadSuppliers();
            
            _ready = true;
            

            Loaded += ProductsPage_Loaded;
        }

        private void ProductsPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadProducts();
            ApplyFilters();
        }

        private void LoadSuppliers()
        {
            try
            {
                using (var db = Core.NewContext())
                {
                    _supplierFilters.Clear();
                    _supplierFilters.Add(new SupplierFilter { Name = "Все производители", IsSelected = true });

                    var suppliers = db.Manufacture.AsNoTracking().OrderBy(m => m.Name).Select(m => m.Name).ToList();
                    foreach (var s in suppliers)
                    {
                        _supplierFilters.Add(new SupplierFilter { Name = s, IsSelected = false });
                    }

                    SupplierBox.ItemsSource = _supplierFilters;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось выполнить операцию:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }
        private void SupplierCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.DataContext is SupplierFilter clickedFilter)
            {
                if (clickedFilter.IsSelected)
                {
                    if (clickedFilter.Name == "Все производители")
                    {
                        foreach (var f in _supplierFilters.Where(x => x.Name != "Все производители"))
                            f.IsSelected = false;
                    }

                    else
                    {
                        var allFilter = _supplierFilters.FirstOrDefault(x => x.Name == "Все производители");
                        if (allFilter != null) allFilter.IsSelected = false;
                    }
                }
                else
                {

                    if (!_supplierFilters.Any(x => x.IsSelected))
                    {
                        var allFilter = _supplierFilters.FirstOrDefault(x => x.Name == "Все производители");
                        if (allFilter != null) allFilter.IsSelected = true;
                    }
                }


                SupplierBox.Items.Refresh();
                ApplyFilters();
            }
        }

        private void SupplierBox_DropDownClosed(object sender, EventArgs e)
        {
            int selectedCount = _supplierFilters.Count(x => x.IsSelected && x.Name != "Все производители");

            if (selectedCount == 0)
                SupplierBox.Text = "Все производители";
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


                var selectedSuppliers = _supplierFilters.Where(x => x.IsSelected && x.Name != "Все производители").Select(x => x.Name).ToList();

                if (selectedSuppliers.Count > 0)
                {
                    q = q.Where(p => selectedSuppliers.Contains(p.Manufacture)).ToList();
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