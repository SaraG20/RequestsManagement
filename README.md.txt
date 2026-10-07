#  Requests Management – Execution Guide

* האפיון המלא, תוכנית העבודה וניתוח הביצועים מוגשים בנפרד במסמך התיעוד הרשמי (PDF).
* בריצה הראשונה של השרת, מנגנון ה-Seeding יג'נרט אוטומטית 100,000 רשומות בדיקה בבסיס הנתונים.

---

 1. Backend (.NET)
הדרך המומלצת והמהירה ביותר להרצה היא מתוך ה-Visual Studio:
1. יש לפתוח את קובץ ה-Solution (`.sln`) בתוך **Visual Studio**.
2. יש לוודא כי פרויקט `RequestsManagement.Api` מוגדר כ-Startup Project.
3. יש ללחוץ על כפתור ה-**Play הירוק** (או מקש `F5`) להפעלת השרת ופתיחת דף ה-Swagger אוטומטית.

*הערה: המערכת משתמשת ב-EnsureCreatedAsync(), ולכן בסיס הנתונים והטבלאות יוקמו אוטומטית בריצה הראשונה ללא צורך בהרצת פקודות מגרציה ידניות.*

---

2. Frontend (Angular)
להרצה מתוך תיקיית ה-UI (`requests-management-ui`):
```bash
npm install
ng serve
```
* **URL המערכת בדפדפן:** http://localhost:4200/
