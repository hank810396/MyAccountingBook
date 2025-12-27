namespace MyAccountingBook
{
    public class CategoryItem
    {
        public int ID { get; set; }
        public string Name { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}
