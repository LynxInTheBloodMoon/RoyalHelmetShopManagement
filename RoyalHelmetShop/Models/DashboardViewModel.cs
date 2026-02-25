using System.Collections.Generic;

namespace RoyalHelmetShop.Models
{
    public class DashboardViewModel
    {
        // 4 Thẻ thống kê
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int TotalCustomers { get; set; }
        public int PendingOrders { get; set; }

        // Dữ liệu cho Biểu đồ Doanh thu (7 ngày qua)
        public List<string> ChartLabels { get; set; } = new List<string>();
        public List<decimal> ChartData { get; set; } = new List<decimal>();

        // Danh sách Đơn hàng Mới nhất (để hiển thị 5 đơn)
        public List<Order> RecentOrders { get; set; } = new List<Order>();
        public List<string> MonthlyRevenueLabels { get; set; } = new List<string>();
        public List<decimal> MonthlyRevenueData { get; set; } = new List<decimal>();

        public List<string> TopProductsLabels { get; set; } = new List<string>();
        public List<decimal> TopProductsData { get; set; } = new List<decimal>();
        public List<string> QuarterlyLabels { get; set; } = new List<string>();
        public List<decimal> QuarterlyData { get; set; } = new List<decimal>();
        // 1. Cảnh báo tồn kho
        public List<ProductVariant> LowStockItems { get; set; } = new List<ProductVariant>();

        // 2. Dữ liệu biểu đồ trạng thái đơn hàng
        public List<string> OrderStatusLabels { get; set; } = new List<string>();
        public List<int> OrderStatusData { get; set; } = new List<int>();
    }
}