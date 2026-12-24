# Позиції замовлення та пагінація

GET /api/items?orderId=1&page=2&size=5 повертає другу сторінку позицій замовлення. Сортування за Id забезпечує сталий порядок.

[Основний код](StoreApi/ItemsController.cs) · [Запуск](StoreApi/README.md) · [Тести](StoreApi.Tests)

Потрібен .NET 8 SDK. Для тестів потрібен SQL Server LocalDB у Windows.

```powershell
dotnet test
```
