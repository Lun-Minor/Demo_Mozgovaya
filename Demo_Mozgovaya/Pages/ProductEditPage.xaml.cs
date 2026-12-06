using Demo_Mozgovaya.Helpers;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Demo_Mozgovaya.Pages
{
    
    public partial class ProductEditPage : Page
    {
      

        private readonly int? _productId;
        private string _photoName = "";        
        private string _newPhotoPath;          

        public ProductEditPage(int? productId)
        {
            InitializeComponent();
            _productId = productId;

            Title = productId.HasValue ? "Редактирование товара" : "Добавление товара";
            HeaderText.Text = Title;

            
            IdPanel.Visibility = productId.HasValue ? Visibility.Visible : Visibility.Collapsed;
            PhotoImage.Source = ImageHelper.Placeholder;

            try
            {
                using (var db = Core.NewContext())
                {
                    var categories = db.Category.OrderBy(c => c.Name).ToList();
                    var manufactures = db.Manufacture.OrderBy(m => m.Name).ToList();
                    var suppliers = db.Supplier.OrderBy(s => s.Name).ToList();

                    CategoryBox.ItemsSource = categories;
                    ManufactureBox.ItemsSource = manufactures;
                    SupplierBox.ItemsSource = suppliers;

                    if (productId.HasValue)
                    {
                        int id = productId.Value;
                        var p = db.Product.FirstOrDefault(x => x.ID_Tovar == id);
                        if (p == null)
                        {
                            MessageBox.Show("Товар не найден.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        
                        IdBox.Text = p.ID_Tovar.ToString();
                        ArticulBox.Text = p.Articul;
                        NameBox.Text = p.Name;
                        UnitBox.Text = p.Ediniza_izmereninia;
                        PriceBox.Text = p.Price.ToString("0.##");
                        SaleBox.Text = p.Sale.ToString("0.##");
                        StockBox.Text = p.Stock.ToString();
                        DescriptionBox.Text = p.Description;
                        _photoName = p.Photo ?? "";
                        PhotoImage.Source = ImageHelper.Load(_photoName);

                        CategoryBox.SelectedItem = categories.FirstOrDefault(c => c.ID_Category == p.ID_Category);
                        ManufactureBox.SelectedItem = manufactures.FirstOrDefault(m => m.ID_Manufacture == p.ID_Manufacture);
                        SupplierBox.SelectedItem = suppliers.FirstOrDefault(s => s.ID_Supplier == p.ID_Supplier);
                    }
                    else
                    {
                        
                        SaleBox.Text = "0";
                        StockBox.Text = "0";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить данные:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// перевод текста в тип decimal
        /// </summary>
        private static bool TryParseDecimal(string text, out decimal value)
        {
            return decimal.TryParse((text ?? "").Trim().Replace('.', ','), out value);
        }

        private void BtnPhoto_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выбор фото товара",
                Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
            };

            if (dialog.ShowDialog() != true) 
                return;

            try
            {
                
                if (!ImageHelper.FitsLimit(dialog.FileName))
                {
                    MessageBox.Show("Размер изображения больше 300 × 200 пикселей. Выберите изображение поменьше.", "Слишком большое изображение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                PhotoImage.Source = ImageHelper.LoadFile(dialog.FileName);
                _newPhotoPath = dialog.FileName;
            }
            catch
            {
                MessageBox.Show("Не удалось открыть выбранное изображение. Выберите файл в формате JPG или PNG.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            
            var errors = new List<string>();

            string articul = ArticulBox.Text.Trim();
            string name = NameBox.Text.Trim();
            string unit = UnitBox.Text.Trim();

            if (articul.Length == 0) errors.Add("Укажите артикул.");
            if (name.Length == 0) errors.Add("Укажите наименование товара.");
            if (unit.Length == 0) errors.Add("Укажите единицу измерения.");

            if (!(CategoryBox.SelectedItem is Category)) errors.Add("Выберите категорию.");
            if (!(ManufactureBox.SelectedItem is Manufacture)) errors.Add("Выберите производителя.");
            if (!(SupplierBox.SelectedItem is Supplier)) errors.Add("Выберите поставщика.");

            decimal price;
            if (!TryParseDecimal(PriceBox.Text, out price) || price < 0 || price > 99999999m)
                errors.Add("Цена должна быть числом не меньше 0.");

            decimal sale;
            if (!TryParseDecimal(SaleBox.Text, out sale) || sale < 0 || sale > 100)
                errors.Add("Скидка должна быть числом от 0 до 100.");

            int stock;
            if (!int.TryParse(StockBox.Text.Trim(), out stock) || stock < 0)
                errors.Add("Количество на складе должно быть целым числом не меньше 0.");

            if (errors.Count > 0)
            {
                MessageBox.Show(string.Join("\n", errors), "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            price = Math.Round(price, 2);
            sale = Math.Round(sale, 2);

            
            try
            {
                using (var db = Core.NewContext())
                {
                    int selfId = _productId ?? 0;

            
                    if (db.Product.Any(p => p.Articul == articul && p.ID_Tovar != selfId))
                    {
                        MessageBox.Show("Товар с таким артикулом уже существует.", "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

            
                    string photo = _photoName;
                    if (_newPhotoPath != null)
                        photo = ImageHelper.Import(_newPhotoPath);

                    Product product;
                    if (_productId.HasValue)
                    {
                        int id = _productId.Value;
                        product = db.Product.FirstOrDefault(p => p.ID_Tovar == id);
                        
                    }
                    else
                    {
                        product = new Product();
                        db.Product.Add(product);
                    }


                    product.Articul = articul;
                    product.Name = name;
                    product.Ediniza_izmereninia = unit;
                    product.Price = price;
                    product.Sale = sale;
                    product.Stock = stock;
                    product.Description = DescriptionBox.Text.Trim();
                    product.Photo = photo ?? "";


                    if (CategoryBox.SelectedItem is Category selectedCategory)
                        product.ID_Category = selectedCategory.ID_Category;
                    if (ManufactureBox.SelectedItem is Manufacture selectedManufacture)
                        product.ID_Manufacture = selectedManufacture.ID_Manufacture;
                    if (SupplierBox.SelectedItem is Supplier selectedSupplier)
                        product.ID_Supplier = selectedSupplier.ID_Supplier;

                    db.SaveChanges();


                    if (_newPhotoPath != null && !string.IsNullOrEmpty(_photoName) && _photoName != photo)
                    {
                        string oldPhoto = _photoName;
                        if (!db.Product.Any(p => p.Photo == oldPhoto))
                        {
                            ImageHelper.Delete(oldPhoto);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить товар:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            NavigationService.GoBack();
        }
    }
}