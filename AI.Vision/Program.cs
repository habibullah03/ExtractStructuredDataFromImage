using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OllamaSharp;

var builder = Host.CreateApplicationBuilder();

builder.Services.AddChatClient(
    new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2-vision:latest"));

var app = builder.Build();

var chatClient = app.Services.GetRequiredService<IChatClient>();

//var message = new ChatMessage(ChatRole.User, "What's in this image?");
//message.Contents.Add(new DataContent(File.ReadAllBytes("receipts/receipt_1.png"), "image/png"));

//var response = await chatClient.GetResponseAsync([message]);

//Console.WriteLine(response.Text);

//var message = new ChatMessage(ChatRole.User,
//    """
//    Extract all line items from this receipt.
//    Respond in JSON format with this structure:
//    {
//        "items": [
//            {
//                "name": "item name",
//                "quantity": 1.500,
//                "unitPrice": 0.00,
//                "totalPrice": 0.00
//            }
//        ],
//        "subtotal": 0.00
//    }
//    """);
//message.Contents.Add(new DataContent(File.ReadAllBytes("receipts/receipt_1.png"), "image/png"));

//var response = await chatClient.GetResponseAsync([message]);

//Console.WriteLine(response.Text);

var systemMessage = new ChatMessage(ChatRole.System,
    """
    You are a receipt parsing assistant. Extract all line items from the receipt image.
    For each line item, extract the name, quantity, unit price, and total price.
    Quantity can be a decimal number (e.g. weight in kg like 0.550 or 1.105).
    Extract the subtotal which is the final total amount shown on the receipt.
    IMPORTANT: Read every digit exactly as printed on the receipt.
    Pay very close attention to each decimal digit - do NOT round or approximate.
    For example, if the receipt shows 1.105, report exactly 1.105, not 1.1 or 1.2.
    Verify that quantity * unitPrice = totalPrice for each line item.
    Don't invent items that aren't on the receipt.

    DECIMAL FORMAT: Receipts may use different number formats depending on locale.
    - Some use period as decimal separator: 7,499.00 (seven thousand four hundred ninety-nine)
    - Some use comma as decimal separator: 7.499,00 (seven thousand four hundred ninety-nine)
    First, detect which format the receipt uses by examining the numbers on it.
    Then, always output numbers in the JSON using a period as the decimal separator.
    For example: 7499.00, not 7.499,00 or 7,499.00.
    """);

var message = new ChatMessage(ChatRole.User,
    """
    Extract all line items from this receipt.
    Respond in JSON format with this structure:
    {
        "items": [
            {
                "name": "item name",
                "quantity": 1.500,
                "unitPrice": 0.00,
                "totalPrice": 0.00
            }
        ],
        "subtotal": 0.00
    }
    """);
message.Contents.Add(new DataContent(File.ReadAllBytes("receipts/receipt_2.jpg"), "image/jpg"));

//var response = await chatClient.GetResponseAsync<Receipt>(
//    [systemMessage, message],
//    new ChatOptions
//    {
//        Temperature = 0
//    });

//if (response.Result is { } receipt)
//{
//    Console.WriteLine($"\nExtracted {receipt.Items.Count} line items:");
//    foreach (var item in receipt.Items)
//    {
//        Console.WriteLine(
//            $"  {item.Name} - Qty: {item.Quantity} x {item.UnitPrice:C} = {item.TotalPrice:C}");
//    }

//    Console.WriteLine($"  Subtotal: {receipt.Subtotal:C}");
//}

const int runs = 5;
Console.WriteLine($"\n--- Consistency test ({runs} runs) ---");

var results = new List<Receipt>();
for (int i = 0; i < runs; i++)
{
    Console.WriteLine($"\nRun {i + 1}...");
    var testResponse = await chatClient.GetResponseAsync<Receipt>(
        [systemMessage, message],
        new ChatOptions { Temperature = 0 });

    if (testResponse.Result is { } r)
    {
        results.Add(r);
        Console.WriteLine($"  Items: {r.Items.Count}, Subtotal: {r.Subtotal:C}");
        foreach (var item in r.Items)
        {
            Console.WriteLine(
                $"    {item.Name} - Qty: {item.Quantity} x {item.UnitPrice:C} = {item.TotalPrice:C}");
        }
    }
}

// Compare results
Console.WriteLine("\n--- Comparison ---");
var baseline = results[0];
for (int i = 1; i < results.Count; i++)
{
    bool match = baseline.Subtotal == results[i].Subtotal
                 && baseline.Items.Count == results[i].Items.Count
                 && baseline.Items.Zip(results[i].Items).All(pair =>
                     pair.First.Name == pair.Second.Name
                     && pair.First.Quantity == pair.Second.Quantity
                     && pair.First.UnitPrice == pair.Second.UnitPrice
                     && pair.First.TotalPrice == pair.Second.TotalPrice);

    Console.WriteLine($"  Run 1 vs Run {i + 1}: {(match ? "MATCH" : "DIFFERENT")}");
}


public class Receipt
{
    public List<LineItem> Items { get; set; } = [];

    public decimal Subtotal { get; set; }
}

public class LineItem
{
    public string Name { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TotalPrice { get; set; }
}
