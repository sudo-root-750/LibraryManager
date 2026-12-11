# 📚 Library Manager

A simple, offline library management app for Android, built with Unity 2022.3 LTS and C#.

## ✨ Features

- 📖 **Books:** add, delete and search by title or author
- 👤 **Members:** add and delete library members
- 🔄 **Loans:** lend books for 14 days, record returns, highlight overdue loans
- 💾 **Offline storage:** data is saved locally as JSON, no server required
- 📱 **Mobile-first UI:** portrait layout, touch-friendly, built entirely from code

## 🛠 Tech Stack

- Unity 2022.3.62f1 (LTS)
- C# and uGUI
- JSON storage via `JsonUtility`
- Android (API 24+, IL2CPP, ARM64)

## 🚀 Getting Started

1. Install **Unity 2022.3.62f1** with the Android Build Support, OpenJDK and Android SDK & NDK modules.
2. In Unity Hub, choose **Add → Add project from disk** and select this folder.
3. Wait for the first import. The scene and Android settings are created automatically (or use **Library → Setup Project**).
4. Open `Assets/Scenes/Main.unity` and press **Play**.

## 📦 Build an APK

Use **Library → Build APK**. The file is created at `Builds/LibraryManager.apk`.

## 🗂 Project Structure

```
Assets/
  Editor/    Project setup and APK build menu
  Scripts/
    Models/  Book, Member, Loan
    Data/    LibraryData, DataManager
    UI/      LibraryApp
```

## ⚠️ Limitations

- English interface only (Persian/RTL is planned).
- Fixed 14-day loan period.
- No editing of existing records or data backup yet.

## 📄 License

Add a license of your choice before making the repository public.
