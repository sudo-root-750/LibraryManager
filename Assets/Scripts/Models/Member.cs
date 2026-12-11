using System;

[Serializable]
public class Member
{
    public string id;
    public string fullName;
    public string phone;

    public Member() { }

    public Member(string fullName, string phone)
    {
        id = Guid.NewGuid().ToString();
        this.fullName = fullName;
        this.phone = phone;
    }
}
