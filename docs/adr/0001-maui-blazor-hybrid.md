# .NET MAUI Blazor Hybrid for Android and Windows

The app has to run on an Android phone and a Windows PC, stay in the .NET ecosystem, and look noticeably better than Table Habit. We chose .NET MAUI Blazor Hybrid: one C# codebase that ships as a native installable app on both platforms, with local storage so it works offline. Its UI is drawn in HTML/CSS inside a web view, which makes a carefully designed custom look much easier to achieve than XAML.

## Considered Options

- **MAUI with XAML UI**: fully native controls, but much harder to style to a bespoke design.
- **Blazor PWA**: no install step, but weaker offline storage and notifications on mobile, and it would need hosting.

## Consequences

The UI is web technology even though the app is native. Anything that needs the device (OneDrive sign-in, file storage) goes through MAUI platform APIs, not browser APIs.
