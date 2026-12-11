using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Builds the whole UI from code, so no manual scene wiring is needed.
// It starts automatically when any scene loads (see Boot()).
public class LibraryApp : MonoBehaviour
{
    static readonly Color BgColor = new Color32(244, 246, 250, 255);
    static readonly Color Primary = new Color32(41, 98, 255, 255);
    static readonly Color Green = new Color32(46, 160, 90, 255);
    static readonly Color Red = new Color32(214, 69, 65, 255);
    static readonly Color Dark = new Color32(30, 34, 45, 255);
    static readonly Color Gray = new Color32(120, 126, 140, 255);
    static readonly Color TabIdle = new Color32(90, 98, 120, 255);

    Font font;
    GameObject[] pages = new GameObject[3];
    Image[] tabImages = new Image[3];
    Transform booksList, membersList, loansList, pickerList;
    InputField bSearch, bTitle, bAuthor, bCopies, mName, mPhone;
    GameObject picker, toastObj;
    Text pickerTitle, toastText;
    Coroutine toastRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (UnityEngine.Object.FindObjectOfType<LibraryApp>() == null)
            new GameObject("LibraryApp").AddComponent<LibraryApp>();
    }

    void Start()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        BuildUI();
        ShowTab(0);
    }

    // =====================================================================
    //  UI construction
    // =====================================================================
    void BuildUI()
    {
        var canvasObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        var bg = NewRect("Background", canvasObj.transform);
        Stretch(bg, 0, 0, 0, 0);
        AddImage(bg, BgColor);

        // Safe area (notches / rounded corners)
        var root = NewRect("SafeArea", canvasObj.transform);
        Rect sa = Screen.safeArea;
        root.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
        root.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        // Header
        var header = Bar(root, true, 130);
        AddImage(header, Primary);
        var title = MakeText(header, "Library Manager", 52, Color.white, TextAnchor.MiddleCenter);
        title.fontStyle = FontStyle.Bold;
        Stretch(title.rectTransform, 0, 0, 0, 0);

        // Tabs
        var tabs = Bar(root, false, 130);
        AddImage(tabs, Dark);
        var tabLayout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
        tabLayout.childControlWidth = true;
        tabLayout.childControlHeight = true;
        tabLayout.childForceExpandWidth = true;
        tabLayout.childForceExpandHeight = true;
        string[] tabNames = { "Books", "Members", "Loans" };
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            Button b = MakeButton(tabs, tabNames[i], TabIdle, () => ShowTab(index), 130);
            tabImages[i] = b.GetComponent<Image>();
        }

        // Content area between header and tabs
        var area = NewRect("Content", root);
        Stretch(area, 0, 130, 0, 130);

        pages[0] = BuildBooksPage(area);
        pages[1] = BuildMembersPage(area);
        pages[2] = BuildLoansPage(area);

        BuildPicker(root);
        BuildToast(root);
    }

    GameObject BuildBooksPage(Transform parent)
    {
        RectTransform pageRoot;
        Transform c = MakeScroll(parent, out pageRoot);

        bSearch = MakeInput(c, "Search title or author");
        bSearch.onValueChanged.AddListener(_ => RefreshBooks());

        MakeText(c, "Add a book", 42, Dark, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
        bTitle = MakeInput(c, "Title");
        bAuthor = MakeInput(c, "Author");
        bCopies = MakeInput(c, "Copies (default 1)", InputField.ContentType.IntegerNumber);
        MakeButton(c, "Add Book", Primary, AddBook);

        MakeText(c, "Books", 42, Dark, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
        booksList = MakeHolder(c);
        return pageRoot.gameObject;
    }

    GameObject BuildMembersPage(Transform parent)
    {
        RectTransform pageRoot;
        Transform c = MakeScroll(parent, out pageRoot);

        MakeText(c, "Add a member", 42, Dark, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
        mName = MakeInput(c, "Full name");
        mPhone = MakeInput(c, "Phone", InputField.ContentType.IntegerNumber);
        MakeButton(c, "Add Member", Primary, AddMember);

        MakeText(c, "Members", 42, Dark, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
        membersList = MakeHolder(c);
        return pageRoot.gameObject;
    }

    GameObject BuildLoansPage(Transform parent)
    {
        RectTransform pageRoot;
        Transform c = MakeScroll(parent, out pageRoot);

        MakeText(c, "Loans", 42, Dark, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
        loansList = MakeHolder(c);
        return pageRoot.gameObject;
    }

    // Overlay used to choose which member borrows a book
    void BuildPicker(Transform parent)
    {
        var overlay = NewRect("Picker", parent);
        Stretch(overlay, 0, 0, 0, 0);
        AddImage(overlay, new Color(0, 0, 0, 0.6f));
        picker = overlay.gameObject;

        var box = NewRect("Box", overlay);
        box.anchorMin = new Vector2(0.05f, 0.12f);
        box.anchorMax = new Vector2(0.95f, 0.88f);
        box.offsetMin = Vector2.zero;
        box.offsetMax = Vector2.zero;
        AddImage(box, Color.white);
        var v = box.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(24, 24, 24, 24);
        v.spacing = 16;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        pickerTitle = MakeText(box, "", 42, Dark, TextAnchor.MiddleLeft);
        pickerTitle.fontStyle = FontStyle.Bold;

        RectTransform scrollRoot;
        pickerList = MakeScroll(box, out scrollRoot);
        var le = scrollRoot.gameObject.AddComponent<LayoutElement>();
        le.flexibleHeight = 1;
        le.minHeight = 200;

        MakeButton(box, "Cancel", Gray, () => picker.SetActive(false));
        picker.SetActive(false);
    }

    void BuildToast(Transform parent)
    {
        var r = NewRect("Toast", parent);
        r.anchorMin = new Vector2(0.08f, 0);
        r.anchorMax = new Vector2(0.92f, 0);
        r.pivot = new Vector2(0.5f, 0);
        r.sizeDelta = new Vector2(0, 110);
        r.anchoredPosition = new Vector2(0, 150);
        var img = AddImage(r, new Color(0.1f, 0.1f, 0.12f, 0.95f));
        img.raycastTarget = false;
        toastText = MakeText(r, "", 36, Color.white, TextAnchor.MiddleCenter);
        Stretch(toastText.rectTransform, 16, 0, 16, 0);
        toastObj = r.gameObject;
        toastObj.SetActive(false);
    }

    // =====================================================================
    //  Tabs / refresh
    // =====================================================================
    void ShowTab(int index)
    {
        for (int i = 0; i < 3; i++)
        {
            pages[i].SetActive(i == index);
            tabImages[i].color = i == index ? Primary : TabIdle;
        }
        RefreshAll();
    }

    void RefreshAll()
    {
        RefreshBooks();
        RefreshMembers();
        RefreshLoans();
    }

    void RefreshBooks()
    {
        Clear(booksList);
        string q = bSearch.text.Trim().ToLowerInvariant();
        int shown = 0;

        foreach (Book book in DataManager.Data.books)
        {
            if (q != "" && !(book.title.ToLowerInvariant().Contains(q) ||
                             book.author.ToLowerInvariant().Contains(q)))
                continue;
            shown++;

            string id = book.id;
            RectTransform card = MakeCard(booksList);
            string author = string.IsNullOrEmpty(book.author) ? "Unknown author" : book.author;
            MakeCardText(card, "<b>" + book.title + "</b>\n<size=32>" + author + "  •  " +
                               book.availableCopies + "/" + book.totalCopies + " available</size>");
            MakeCardButton(card, "Lend", Green, () => OpenPicker(id));
            MakeCardButton(card, "Delete", Red, () =>
            {
                string err = DataManager.DeleteBook(id);
                Toast(err ?? "Book deleted");
                RefreshAll();
            });
        }

        if (shown == 0) MakeText(booksList, "No books found", 38, Gray, TextAnchor.MiddleCenter);
    }

    void RefreshMembers()
    {
        Clear(membersList);
        foreach (Member m in DataManager.Data.members)
        {
            string id = m.id;
            RectTransform card = MakeCard(membersList);
            string phone = string.IsNullOrEmpty(m.phone) ? "No phone" : m.phone;
            MakeCardText(card, "<b>" + m.fullName + "</b>\n<size=32>" + phone + "</size>");
            MakeCardButton(card, "Delete", Red, () =>
            {
                string err = DataManager.DeleteMember(id);
                Toast(err ?? "Member deleted");
                RefreshAll();
            });
        }

        if (DataManager.Data.members.Count == 0)
            MakeText(membersList, "No members yet", 38, Gray, TextAnchor.MiddleCenter);
    }

    void RefreshLoans()
    {
        Clear(loansList);
        string today = Loan.Today();
        var loans = DataManager.Data.loans;

        // Active loans first (newest first), then returned ones
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = loans.Count - 1; i >= 0; i--)
            {
                Loan loan = loans[i];
                if (loan.IsReturned != (pass == 1)) continue;

                Book book = DataManager.GetBook(loan.bookId);
                Member member = DataManager.GetMember(loan.memberId);
                string bookName = book != null ? book.title : "(deleted book)";
                string memberName = member != null ? member.fullName : "(deleted member)";

                string status;
                if (loan.IsReturned)
                    status = "<color=#787E8C>Returned " + loan.returnDate + "</color>";
                else if (string.CompareOrdinal(loan.dueDate, today) < 0)
                    status = "<color=#D64541>OVERDUE - due " + loan.dueDate + "</color>";
                else
                    status = "Due " + loan.dueDate;

                RectTransform card = MakeCard(loansList);
                MakeCardText(card, "<b>" + bookName + "</b>\n<size=32>" + memberName + "\n" + status + "</size>");

                if (!loan.IsReturned)
                {
                    string loanId = loan.id;
                    MakeCardButton(card, "Return", Primary, () =>
                    {
                        string err = DataManager.Return(loanId);
                        Toast(err ?? "Book returned");
                        RefreshAll();
                    });
                }
            }
        }

        if (loans.Count == 0) MakeText(loansList, "No loans yet", 38, Gray, TextAnchor.MiddleCenter);
    }

    // =====================================================================
    //  Actions
    // =====================================================================
    void AddBook()
    {
        string title = bTitle.text.Trim();
        if (title == "") { Toast("Title is required"); return; }

        int copies;
        if (!int.TryParse(bCopies.text, out copies) || copies < 1) copies = 1;

        DataManager.AddBook(new Book(title, bAuthor.text.Trim(), copies));
        bTitle.text = "";
        bAuthor.text = "";
        bCopies.text = "";
        RefreshBooks();
        Toast("Book added");
    }

    void AddMember()
    {
        string name = mName.text.Trim();
        if (name == "") { Toast("Name is required"); return; }

        DataManager.AddMember(new Member(name, mPhone.text.Trim()));
        mName.text = "";
        mPhone.text = "";
        RefreshMembers();
        Toast("Member added");
    }

    void OpenPicker(string bookId)
    {
        Book book = DataManager.GetBook(bookId);
        if (book == null) return;
        if (book.availableCopies < 1) { Toast("No copies available"); return; }
        if (DataManager.Data.members.Count == 0) { Toast("Add a member first (Members tab)"); return; }

        pickerTitle.text = "Lend \"" + book.title + "\" to:";
        Clear(pickerList);
        foreach (Member m in DataManager.Data.members)
        {
            string memberId = m.id;
            MakeButton(pickerList, m.fullName, Primary, () =>
            {
                string err = DataManager.Lend(bookId, memberId, 14);
                picker.SetActive(false);
                Toast(err ?? "Lent for 14 days");
                RefreshAll();
            });
        }
        picker.SetActive(true);
    }

    void Toast(string message)
    {
        toastText.text = message;
        toastObj.SetActive(true);
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(HideToast());
    }

    IEnumerator HideToast()
    {
        yield return new WaitForSeconds(2f);
        toastObj.SetActive(false);
    }

    // =====================================================================
    //  UI helpers
    // =====================================================================
    RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    // Stretch to fill parent with the given margins (left, bottom, right, top)
    void Stretch(RectTransform r, float left, float bottom, float right, float top)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(left, bottom);
        r.offsetMax = new Vector2(-right, -top);
    }

    RectTransform Bar(Transform parent, bool top, float height)
    {
        var r = NewRect(top ? "Header" : "Tabs", parent);
        float y = top ? 1 : 0;
        r.anchorMin = new Vector2(0, y);
        r.anchorMax = new Vector2(1, y);
        r.pivot = new Vector2(0.5f, y);
        r.sizeDelta = new Vector2(0, height);
        r.anchoredPosition = Vector2.zero;
        return r;
    }

    Image AddImage(RectTransform r, Color color)
    {
        var img = r.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    Text MakeText(Transform parent, string content, int size, Color color, TextAnchor anchor)
    {
        var r = NewRect("Text", parent);
        var t = r.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = size;
        t.color = color;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    Button MakeButton(Transform parent, string label, Color color, UnityAction onClick, float height = 110)
    {
        var r = NewRect(label, parent);
        var img = AddImage(r, color);
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(onClick);
        var le = r.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        var t = MakeText(r, label, 40, Color.white, TextAnchor.MiddleCenter);
        t.fontStyle = FontStyle.Bold;
        Stretch(t.rectTransform, 8, 0, 8, 0);
        return b;
    }

    InputField MakeInput(Transform parent, string placeholder,
                         InputField.ContentType type = InputField.ContentType.Standard)
    {
        var r = NewRect("Input", parent);
        var img = AddImage(r, Color.white);
        var field = r.gameObject.AddComponent<InputField>();
        field.targetGraphic = img;
        var le = r.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 110;

        var text = MakeText(r, "", 40, Dark, TextAnchor.MiddleLeft);
        text.supportRichText = false;
        Stretch(text.rectTransform, 24, 6, 24, 6);
        var ph = MakeText(r, placeholder, 40, Gray, TextAnchor.MiddleLeft);
        ph.fontStyle = FontStyle.Italic;
        Stretch(ph.rectTransform, 24, 6, 24, 6);

        field.textComponent = text;
        field.placeholder = ph;
        field.contentType = type;
        return field;
    }

    // Scroll view with a vertical layout; returns the content transform
    Transform MakeScroll(Transform parent, out RectTransform scrollRoot)
    {
        var root = NewRect("Scroll", parent);
        if (parent.GetComponent<LayoutGroup>() == null) Stretch(root, 0, 0, 0, 0);
        AddImage(root, new Color(0, 0, 0, 0.03f));
        var scroll = root.gameObject.AddComponent<ScrollRect>();

        var viewport = NewRect("Viewport", root);
        Stretch(viewport, 0, 0, 0, 0);
        AddImage(viewport, new Color(1, 1, 1, 0.01f));
        viewport.gameObject.AddComponent<RectMask2D>();

        var content = NewRect("Content", viewport);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(24, 24, 24, 24);
        v.spacing = 16;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 40;

        scrollRoot = root;
        return content;
    }

    // Vertical container for list items (refilled on every refresh)
    Transform MakeHolder(Transform parent)
    {
        var r = NewRect("List", parent);
        var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 16;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return r;
    }

    RectTransform MakeCard(Transform parent)
    {
        var r = NewRect("Card", parent);
        AddImage(r, Color.white);
        var h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(24, 24, 18, 18);
        h.spacing = 16;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        return r;
    }

    void MakeCardText(Transform card, string content)
    {
        var t = MakeText(card, content, 40, Dark, TextAnchor.MiddleLeft);
        var le = t.gameObject.AddComponent<LayoutElement>();
        le.flexibleWidth = 1;
        le.minWidth = 0;
    }

    void MakeCardButton(Transform card, string label, Color color, UnityAction onClick)
    {
        Button b = MakeButton(card, label, color, onClick, 100);
        b.GetComponent<LayoutElement>().preferredWidth = 190;
    }

    void Clear(Transform list)
    {
        for (int i = list.childCount - 1; i >= 0; i--)
        {
            var child = list.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }
}
