namespace shop_project.Models
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Manager = "Manager";
        public const string Customer = "Customer";
        public const string Staff = "Admin,Manager";
    }

    public static class OrderStatus
    {
        public const string Pending = "Pending";
        public const string Paid = "Paid";
        public const string Shipped = "Shipped";
        public const string Delivered = "Delivered";
        public const string Cancelled = "Cancelled";
    }

    public static class ProductStatus
    {
        public const string Active = "Active";
        public const string Inactive = "Inactive";
    }

    public static class ProductTypes
    {
        public const string Physical = "Physical";
        public const string Digital = "Digital";
        public const string GameCurrency = "GameCurrency";
        /// <summary>Points for the fox merchant in the game. Bought here, spent in the game.</summary>
        public const string GamePoints = "GamePoints";
    }

    public static class PaymentMethods
    {
        public const string Balance = "Balance";
        public const string Cash = "Cash";
        public const string Card = "Card";
    }

    public static class PointTypes
    {
        public const string Earn = "Earn";
        public const string Redeem = "Redeem";
        public const string Reversal = "Reversal";
    }

    public static class RewardTypes
    {
        public const string Discount = "Discount";
        public const string FreeShipping = "FreeShipping";
        public const string Product = "Product";
    }

    public static class RedemptionStatus
    {
        public const string Active = "Active";
        public const string Used = "Used";
    }
}
