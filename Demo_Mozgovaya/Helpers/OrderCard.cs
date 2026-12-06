using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace Demo_Mozgovaya.Helpers
{
    /// <summary>
    /// Карточка заказа для списка
    /// </summary>
    public class OrderCard
    {
        
        public OrderCard(Order o, IEnumerable<Order_Tovar> lines)
        {
            Id = o.ID_Order;
            Title = "Заказ № " + o.ID_Order;
            Status = o.Status != null ? o.Status.Name.Trim() : "";
            Address = o.PVZ != null ? o.PVZ.Addres.Trim() : "";
            Client = o.User != null ? CurrentUser.FullNameOf(o.User) : "";
            Code = o.Code_vidachi.ToString();
            DateOrder = o.Date_order.ToString("dd.MM.yyyy");
            DateDelivery = o.Date_delivery.ToString("dd.MM.yyyy");
            Items = string.Join("\n", lines.OrderBy(t => t.ID_Tovar).Select(t => " " + (t.Product != null ? t.Product.Articul + " — " + t.Product.Name : "товар " + t.ID_Tovar) + " × " + t.Quantity));
            Articul = string.Join(", ", lines.OrderBy(t => t.ID_Tovar).Select(t => (t.Product != null ? t.Product.Articul : "№ " + t.ID_Tovar) + " × " + t.Quantity));

        }
        public string Articul { get; private set; }
        public int Id { get; private set; }
        public string Title { get; private set; }
        public string Status { get; private set; }
        public string Address { get; private set; }
        public string Client { get; private set; }
        public string Code { get; private set; }
        public string DateOrder { get; private set; }
        public string DateDelivery { get; private set; }
        public string Items { get; private set; }

        public Visibility AdminVisibility { get { return CurrentUser.IsAdmin ? Visibility.Visible : Visibility.Collapsed; } }
    }

    
    public class OrderLine
    {
        public string Articul { get; set; }
    }


    public class Option
    {
        public Option(int id, string text)
        {
            Id = id;
            Text = text;
        }
        public int Id { get; private set; }
        public string Text { get; private set; }

    }
}
