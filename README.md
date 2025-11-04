# ������-�����������

����������� ���������� Python/FastAPI-������ � ����� �������-���������� ��� Windows (WPF/.NET 8).

## Backend (FastAPI)

### ��������� ���������

```bash
python -m venv .venv
.\.venv\Scripts\activate
python -m pip install --upgrade pip
pip install -r requirements.txt
```

���������� `.env.example` � `.env` � ��������� ���������� MySQL. ��� ���������� ������� ��� ������� ���������� `DISABLE_AI=1`.

### ������� ������ �������

```bash
python start_server.py
```

������ ����� �������� �� ������: http://localhost:8000  
API ������������: http://localhost:8000/docs

### ��������� MySQL (9.4 ���������� � MySQL 8)

1. **��������� ��� MySQL �������:**
   ```bash
   # ��������� ������ �������
   Get-Service -Name "*mysql*"
   ```

2. **�������� ���� ������:**
   ```powershell
   # ��������� � PowerShell (������� ������ root ����� ��������)
   Get-Content scripts/setup_mysql.sql | & "C:\Program Files\MySQL\MySQL Server 9.4\bin\mysql.exe" -u root -p
   ```

3. **��������� .env ����** � ����������� ������� ������������ `bizopt_user`

### �������� � �����������

```bash
# ��������� ��� MySQL 8 ������� � .env ��������
alembic upgrade head
python scripts/seed_data.py
```

������ `seed_data.py` ������ ������� ������ `admin@bizopt.local` (������ `admin123`) � ������� ���������.

### �����

```bash
set DISABLE_AI=1
pytest -vv
```

### ����������

- ��� `DISABLE_AI=0` ������������� ������������ Whisper � NLP-���������.
- ��� ����������� ��������� ����� ������� ������, �������� � ��������� RBAC.
- CI ��� �������� ������� (ruff, black, isort) � pytest.

## Desktop-���������� (WPF .NET 8)

### ����������

- .NET SDK 8.0+
- Visual Studio 2022 (17.8+) ��� `dotnet` CLI
- Windows 10/11 (��� Fluent/Mica)

��������� �������:

```
BizOptimizer.Desktop.sln
L-- src
    +-- App       (WPF UI, MVVM)
    +-- Domain    (������ � ������-�������)
    +-- Infra     (EF Core + �����������, �������)
    L-- Interop   (������ FastAPI)
```

### ���������� �����

- ��������� �������� ����� `products_seed.json` � `expenses_seed.csv` � ������� `data/` (��. `data/README.txt`).
- ��� ������ ������� ���������� �������� ����������� ����� `SeedService`. ��� ���������� ������ �������� �������������� ���������� �����.

### ?? ������ ������� (���� �������)

**�������� ������:**
```powershell
.\start.ps1
```

**�������������� ������:**
```cmd
.\start_app.bat
```

### ��� ���������� �������������:
- ? **MySQL ������** - ����������� � ����������� ������ MySQL80
- ? **���� ������** - ����������� ����������� � biznes_optimizer
- ? **FastAPI backend** - ����������� ������������� ������ Desktop ����������
- ? **Desktop UI** - ����������� ���������������� ���������

### ����� ������� ��������:
- **Desktop ����������** - �������� ��������� (WPF)
- **Web API** - http://localhost:8000
- **API ������������** - http://localhost:8000/docs  
- **Web ���������** - �������� `frontend/index.html` � ��������

### ������������ �����������:
```powershell
python test_backend.py
```

### ������ ������ (��� ����������)

```bash
# �������������� �������
dotnet restore BizOptimizer.Desktop.sln

# ������
dotnet build BizOptimizer.Desktop.sln

# ������
dotnet run --project src/App/App.csproj
```

### �������� ���� ������ (SQLite)

```bash
# �������� ��������
dotnet ef migrations add Init --project src/Infra --startup-project src/App

# ����������
dotnet ef database update --project src/Infra --startup-project src/App
```

### ���������� self-contained

```bash
dotnet publish src/App/App.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true --self-contained true
```

### �������� ����������� UI

- **�������** � ������� + ����� ��������������. ��������������� ������� � ����, ���������� `Total`, ������� � CSV/XLSX. ������� �������: `Ctrl+N`, `Ctrl+S`, `Ctrl+F`, `F5`.
- **����������** � CRUD �� �������, �������� ������� ��� ��� ��������� `BasePrice`.
- **������� ���** � ���������� �� ������� � �������.
- **���������** � ������������ ���� (�������/�����), ����� `bizopt.db`, ��������� ������ �����, �������� �������� `data/`, �������� ����� � FastAPI (`TestBackendCommand` �������� `/health`).

### ���������� � ��������

- `Infra` ���������� EF Core � SQLite (`bizopt.db` ����� � ����������� ������).
- `SeedService` ��������� upsert ��������� � ������ �������� �� CSV (��������� ������ � ���������� ��������� �������, �� �� ��������� �������).
- `Interop.BackendClient` ������� FastAPI �� `/health`; ������� URL ������� ����� `AppConfig.BackendBaseAddress`.

### �������������

- ��� ������ �������� � XAML � UTF-8, UI ���������� ����������� `Wpf.Ui` (Fluent, Mica, ���������� �������).
- ��� ���������� ������� ��� ����� ������������� ����������� ��������������.
- ���������� ���������������� (Compose SPA, ���������� � 1� � �. �.) ������� � `organizer.md`.
