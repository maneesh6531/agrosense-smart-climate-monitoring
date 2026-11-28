AGROSENSE - SMART CLIMATE MONITORING SYSTEM FOR AGRICULTURE
===========================================================

1. PROJECT OVERVIEW
-------------------
AgroSense is an ASP.NET Core MVC web application designed to help farmers and
agricultural users monitor real-time weather conditions, analyze short-term
climate trends, view interactive geographic weather maps, and access
weather-based farming recommendations for any selected location.

All application workspace pages are protected by user authentication, with user
accounts persisted in Supabase PostgreSQL and live weather data retrieved from
WeatherAPI.com.


2. TECHNOLOGY STACK
-------------------
- Language & Framework: C#, ASP.NET Core MVC (.NET 10), Razor Views
- Primary Weather Provider: WeatherAPI.com (forecast & location search APIs)
- Database: Supabase PostgreSQL
- ORM & Migrations: Entity Framework Core + Npgsql PostgreSQL Provider
- Authentication: ASP.NET Core Identity (cookie-based auth & PBKDF2 hashing)
- Frontend & UI: Bootstrap 5, JavaScript, custom CSS (DM Sans & Manrope)
- Data Visualization: Chart.js
- Interactive Mapping: Leaflet.js with OpenStreetMap tiles
- Deployment & Containers: Docker, Render


3. WEATHERAPI.COM INTEGRATION
-----------------------------
AgroSense uses WeatherAPI.com as its primary weather data provider via
Services/WeatherService.cs:
- Current Weather: Temperature, feels-like temperature, relative humidity,
  precipitation, wind speed, weather condition text, and mapped weather codes.
- Three-Day Forecast: Daily max/min temperatures, total rainfall, UV index,
  condition descriptions, and next-24-hour hourly data points.
- City Search & Autocomplete: Live location lookup via WeatherAPI search.json
  (/Climate/SearchPlaces) with 24-hour in-memory caching.
- Caching & Request Coalescing:
  - 15-minute in-memory forecast cache per coordinate pair.
  - Single-flight request coalescing and global semaphore serialization to
    prevent duplicate upstream API calls under concurrent traffic.
  - Persistent stale-cache fallback (memory + App_Data/cache JSON files) and
    HTTP 429 cooldown handling so pages degrade gracefully during rate limits
    or upstream errors.
- Configuration: Configured via the WEATHERAPI_KEY environment variable
  (loaded from .env locally or hosting environment variables in production).


4. AUTHENTICATION SYSTEM
------------------------
AgroSense includes a built-in email and password authentication system:
- Sign Up (/Account/Register): Register with full name, email address,
  password, and password confirmation.
- Sign In (/Account/Login): Authenticate with email address and password.
- Logout (/Account/Logout): CSRF-protected POST sign-out that clears the
  authentication cookie and redirects to the Sign In page.
- Security & Implementation:
  - Powered by ASP.NET Core Identity (ApplicationUser).
  - Passwords are never stored in plain text; Identity hashes passwords
    automatically using PBKDF2.
  - Password rules enforce at least 8 characters with uppercase, lowercase,
    and a digit; email addresses are enforced as unique.
  - Generic login failure message ("Invalid email or password.") prevents
    account enumeration.
  - Cookie-based authentication (AgroSense.Auth, HttpOnly, SameSite=Lax,
    12-hour sliding expiration) with DataProtection keys persisted to
    App_Data/keys.
  - All five ClimateController pages and /Climate/SearchPlaces are protected
    with [Authorize]; unauthenticated visitors are redirected to Sign In.
  - All POST forms include anti-forgery (CSRF) token validation.


5. SUPABASE DATABASE
--------------------
User account records (Id, FullName, Email, PasswordHash, CreatedAt, and
ASP.NET Core Identity tables such as AspNetUsers) are stored in Supabase
PostgreSQL via Entity Framework Core and Npgsql (Data/ApplicationDbContext.cs).

- Schema Management: Managed with Entity Framework Core migrations
  (Migrations/20261128132850_InitialIdentity.cs).
- Configuration: Connected via the SUPABASE_DB_CONNECTION environment
  variable (supports both ADO.NET key-value connection strings and
  postgresql:// URIs). For IPv4/Render compatibility, use the Supabase
  Session pooler connection string (port 5432).
- Security: .env is excluded from Git (.gitignore) and Docker images
  (.dockerignore); never commit credentials.


6. APPLICATION MODULES
----------------------
1. Dashboard (/Climate/Dashboard)
   Displays live current weather metrics (temperature, feels-like, humidity,
   precipitation, wind speed, weather code), city search bar, a 24-hour hourly
   temperature trend chart (Chart.js), and a quick farm advisory summary.

2. Weather Map (/Climate/Map)
   Renders an interactive Leaflet.js map centered on the active coordinates
   using OpenStreetMap tiles, along with a marker, monitoring-area circle,
   and current weather summary card.

3. Analytics (/Climate/Analytics)
   Provides four Chart.js visualizations and summary insights:
   - 3-day daily min/max temperature range
   - Daily rainfall totals
   - Next 24-hour relative humidity
   - Next 24-hour rain probability

4. Forecast (/Climate/Forecast)
   Presents a 3-day outlook with daily weather cards (min/max temperature,
   condition, rainfall, max UV index) and a forecast temperature trend chart.

5. Recommendations (/Climate/Recommendations)
   Generates weather-based farming guidance (MakeRecommendation) alongside
   structured decision-support cards for irrigation planning, temperature
   management, rain/spraying precautions, and sensor integration notes.


7. LOCATION MANAGEMENT
----------------------
Location selection is synchronized centrally across all five modules via
Services/UserLocationService.cs:
- Default Location: Jalandhar (31.2240, 75.7690).
- City Search: Selecting a city from the Dashboard autocomplete populates
  latitude, longitude, and location name.
- Persistence: Selected coordinates and location name are synchronized via
  query parameters, ASP.NET Core Session state, and 30-day persistent cookies
  so navigating between Dashboard, Weather Map, Analytics, Forecast, and
  Recommendations—or refreshing the browser—retains the active location.


8. PROJECT SETUP (LOCAL DEVELOPMENT)
------------------------------------
Prerequisites:
- .NET 10 SDK (10.0.x)
- WeatherAPI.com API key
- Supabase PostgreSQL project (Session pooler connection string)
- Optional: dotnet-ef CLI tool (`dotnet tool install --global dotnet-ef`)

Steps:
1. Clone or open the project folder:
   cd ClimateMonitoringSystem

2. Create a local .env file from .env.example (never commit .env):
   WEATHERAPI_KEY=your_weatherapi_key_here
   SUPABASE_DB_CONNECTION="Host=aws-0-<region>.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<project-ref>;Password=<your_password>;SSL Mode=Require;Trust Server Certificate=true"

3. Restore dependencies and build:
   dotnet restore
   dotnet build

4. Apply Entity Framework Core migrations to Supabase PostgreSQL:
   dotnet ef database update

5. Run the automated verification test suite (weather & location services):
   dotnet run -- --test

6. Start the web application:
   dotnet run
   Open the local URL shown in the console (e.g., https://localhost:14709 or
   http://localhost:14710). Unauthenticated requests open the Sign In page;
   register an account on Sign Up to access the Climate Dashboard.

Docker / Render Deployment Notes:
- The included Dockerfile builds and publishes on .NET 10 ASP.NET runtime
  and listens on port 10000 (ASPNETCORE_URLS=http://0.0.0.0:10000).
- Set WEATHERAPI_KEY and SUPABASE_DB_CONNECTION as environment variables in
  Render (using the Supabase Session pooler connection string).


PROJECT SCOPE NOTICE
--------------------
WeatherAPI.com provides coordinate-based weather measurements and forecasts.
Farm-specific soil moisture, soil pH, and microclimate readings require
dedicated field sensors or manual observation. Recommendations in AgroSense
are general decision-support guidance and not a substitute for agronomic
testing or expert advice.
