namespace HospitalApp;

public class Medication
{
    public string Name { get; }
    public decimal Price { get; }
    public int Stock { get; private set; }

    public Medication(string name, decimal price, int stock)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Назва препарату не може бути порожньою.");
        if (price <= 0)
            throw new ArgumentException("Ціна препарату має бути більшою за 0.");
        if (stock < 0)
            throw new ArgumentException("Кількість на складі не може бути від'ємною.");

        Name = name.Trim();
        Price = price;
        Stock = stock;
    }

    public bool TryBuy(int quantity)
    {
        if (quantity <= 0 || quantity > Stock) return false;
        Stock -= quantity;
        return true;
    }

    public string Describe() => $"{Name} — {Price:F2} грн (залишок: {Stock} шт.)";
}

public class Pharmacy
{
    private readonly List<Medication> _items = new();
    public IReadOnlyList<Medication> Items => _items;

    public Pharmacy(IEnumerable<Medication>? initialItems = null)
    {
        if (initialItems != null)
            _items.AddRange(initialItems);
    }

    public void ReplaceAll(IEnumerable<Medication> items)
    {
        _items.Clear();
        _items.AddRange(items);
    }

    public string Buy(string buyerName, string medicationName, int quantity)
    {
        if (string.IsNullOrWhiteSpace(buyerName))
            throw new ArgumentException("Вкажіть ім'я покупця.");
        if (string.IsNullOrWhiteSpace(medicationName))
            throw new ArgumentException("Вкажіть назву препарату.");
        if (quantity <= 0)
            throw new ArgumentException("Кількість упаковок має бути більшою за 0.");

        var med = _items.FirstOrDefault(m =>
            string.Equals(m.Name, medicationName.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"Препарат «{medicationName.Trim()}» відсутній в аптеці.");

        if (!med.TryBuy(quantity))
            throw new InvalidOperationException($"Недостатньо препарату «{med.Name}» на складі (доступно: {med.Stock} шт.).");

        var total = med.Price * quantity;
        return $"{buyerName.Trim()} придбав(ла) {med.Name} ({quantity} шт.) на суму {total:F2} грн. Залишок: {med.Stock} шт.";
    }
}