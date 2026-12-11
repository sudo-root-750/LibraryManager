using System;
using System.IO;
using System.Linq;
using UnityEngine;

// Static helper: loads/saves library.json and holds all business rules.
// Methods that can fail return an error message (null = success).
public static class DataManager
{
    static LibraryData data;

    static string FilePath
    {
        get { return Path.Combine(Application.persistentDataPath, "library.json"); }
    }

    public static LibraryData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
                data = JsonUtility.FromJson<LibraryData>(File.ReadAllText(FilePath));
        }
        catch (Exception e)
        {
            Debug.LogError("Load failed: " + e.Message);
        }
        if (data == null) data = new LibraryData();
    }

    static void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
        }
        catch (Exception e)
        {
            Debug.LogError("Save failed: " + e.Message);
        }
    }

    // ---------- Books ----------
    public static Book GetBook(string id)
    {
        return Data.books.FirstOrDefault(b => b.id == id);
    }

    public static void AddBook(Book book)
    {
        Data.books.Add(book);
        Save();
    }

    public static string DeleteBook(string id)
    {
        if (Data.loans.Any(l => l.bookId == id && !l.IsReturned))
            return "This book is currently lent out";
        Data.books.RemoveAll(b => b.id == id);
        Save();
        return null;
    }

    // ---------- Members ----------
    public static Member GetMember(string id)
    {
        return Data.members.FirstOrDefault(m => m.id == id);
    }

    public static void AddMember(Member member)
    {
        Data.members.Add(member);
        Save();
    }

    public static string DeleteMember(string id)
    {
        if (Data.loans.Any(l => l.memberId == id && !l.IsReturned))
            return "This member has unreturned books";
        Data.members.RemoveAll(m => m.id == id);
        Save();
        return null;
    }

    // ---------- Loans ----------
    public static string Lend(string bookId, string memberId, int days)
    {
        Book book = GetBook(bookId);
        Member member = GetMember(memberId);
        if (book == null || member == null) return "Book or member not found";
        if (book.availableCopies < 1) return "No copies available";

        Data.loans.Add(new Loan(bookId, memberId, days));
        book.availableCopies--;
        Save();
        return null;
    }

    public static string Return(string loanId)
    {
        Loan loan = Data.loans.FirstOrDefault(l => l.id == loanId);
        if (loan == null) return "Loan not found";
        if (loan.IsReturned) return "Already returned";

        loan.returnDate = Loan.Today();
        Book book = GetBook(loan.bookId);
        if (book != null && book.availableCopies < book.totalCopies)
            book.availableCopies++;
        Save();
        return null;
    }
}
