using System;
using System.Collections.Generic;

[Serializable]
public class LibraryData
{
    public List<Book> books = new List<Book>();
    public List<Member> members = new List<Member>();
    public List<Loan> loans = new List<Loan>();
}
