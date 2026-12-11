using System;
using System.Globalization;

[Serializable]
public class Loan
{
    public string id;
    public string bookId;
    public string memberId;
    public string loanDate;    // yyyy-MM-dd
    public string dueDate;     // yyyy-MM-dd
    public string returnDate;  // empty = not returned yet

    public bool IsReturned => !string.IsNullOrEmpty(returnDate);

    public Loan() { }

    public Loan(string bookId, string memberId, int days)
    {
        id = Guid.NewGuid().ToString();
        this.bookId = bookId;
        this.memberId = memberId;
        loanDate = Today();
        dueDate = DateTime.Now.AddDays(days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        returnDate = "";
    }

    // InvariantCulture so devices with a Persian/Arabic calendar still save ISO dates
    public static string Today()
    {
        return DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
