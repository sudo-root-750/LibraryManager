using System;

[Serializable]
public class Book
{
    public string id;
    public string title;
    public string author;
    public int totalCopies;
    public int availableCopies;

    public Book() { }

    public Book(string title, string author, int copies)
    {
        id = Guid.NewGuid().ToString();
        this.title = title;
        this.author = author;
        totalCopies = copies;
        availableCopies = copies;
    }
}
