# Resolution

A Windows console application that toggles between a 1920x1080 default display profile and a 1080x1080 stretched profile. It also applies display gamma, brightness, contrast, and NVIDIA Digital Vibrance settings.

## Requirements

- Windows
- .NET 10 SDK
- An NVIDIA GPU with a working NVIDIA driver/NVAPI for Digital Vibrance controls
- A display that supports the requested resolution and 165 Hz refresh rate

The program uses Windows display APIs and is not intended to run on macOS or Linux. Run it in a normal Windows session with access to the display; changing display settings may require appropriate permissions.

## Run

1. Clone the repository and open a terminal in its directory:

   ```powershell
   git clone https://github.com/UZBeKHalilov/Resolution.git
   cd Resolution
   ```

2. Restore dependencies and run the project:

   ```powershell
   dotnet restore
   dotnet run --project Resolution.csproj
   ```

The first run restores the `NvAPIWrapper.Net` dependency automatically, so `dotnet restore` is optional if you run `dotnet run` directly.

## Behavior

- If the current display width is 1920 pixels, the program switches to 1080x1080 at 165 Hz and applies the stretched profile.
- Otherwise, it switches to 1920x1080 at 165 Hz and applies the neutral profile.

Make sure your display and driver support the target resolution and refresh rate before running. The NVIDIA Digital Vibrance step requires compatible NVIDIA hardware and drivers; the application reports an NVAPI error if that step is unavailable.
