# StrideProject (add the minimal game here)

This folder holds the minimal Stride game that reproduces the crash. Create it from the editor:

1. **Stride Launcher / GameStudio → New project** → an empty game (any template works). Save it into
   this folder.
2. Open **Game Settings** (the `GameSettings` asset) → **Rendering** → set
   **Default Graphics Profile = Level 11.2**.
3. Ensure the run backend is **Direct3D11** (the default). Run → it crashes at startup with:

   ```
   None of the graphics profiles [Level_11_2] are supported by the Graphics Device.
   The highest available profile is [Level_11_1].
   ```

4. (Optional) Set the backend to **Direct3D12** → also crashes (at device creation);
   **Vulkan** → runs. This backend divergence is the tell that the bug is in the Direct3D
   profile→feature-level mapping, not the enum.

Keep the project as small as possible — an empty scene is enough; the crash happens during device
creation, before anything renders.

Commit the project source (the `.gitignore` at the repo root already excludes `bin/`, `obj/`, and
Stride's `Cache/`).
