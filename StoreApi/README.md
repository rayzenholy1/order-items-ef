# Замовлення і товари

З кореня рішення запустіть `dotnet run --project StoreApi --urls http://localhost:5122`. Відкрийте [Swagger](http://localhost:5122/swagger). База StepPracticeShop26 та два товари створюються під час першого запуску. Для іншого SQL Server задайте ConnectionStrings__Shop з назвою нової порожньої бази.

1. У GET /api/products виберіть товар, далі завантажте через POST /api/products/{productId}/photos файл PNG або JPEG до 2 МіБ.
2. Створіть замовлення через POST /api/orders з тілом `{"buyer":"Олена"}`.
3. У POST /api/items передайте `{"orderId":1,"productId":1,"quantity":2,"price":12.50}`. Підставте отримані ідентифікатори.
4. Для замовлення №1 відкрийте [сторінку з фото](http://localhost:5122/orders/1) або [відповідь у JSON](http://localhost:5122/api/orders/1).
5. Перевірте фільтр і сортування через /api/orders?buyer=Оле&sort=oldest та пагінацію через /api/items?orderId=1&page=1&size=5.

У Postman можна імпортувати [колекцію](Orders.postman_collection.json). Перший запит запам’ятовує номер створеного замовлення. Останній видаляє це замовлення разом із його позиціями.

Для POST /api/users використайте `{"name":"Іван","lastName":"Тест","dateOfBirth":"2001-02-03","phoneNumber":"+380501234567","email":"test@example.org"}`.

Команда `dotnet test StoreApi.Tests` працює з окремою базою StepTest у LocalDB з унікальним суфіксом. Тестові бази залишаються на комп’ютері.
