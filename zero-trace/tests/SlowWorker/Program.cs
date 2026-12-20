// Имитатор зависания перед hello. Не читает реестр и не входит в поставку.
await Task.Delay(TimeSpan.FromSeconds(15));
