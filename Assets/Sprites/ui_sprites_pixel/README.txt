PIXEL UI SPRITES (Top Down Shooter)
1x/ = native pixel art (1 art pixel = 1 texel). 4x/ = same, scaled x4 (nearest) = the size used in the mockup.

UNITY IMPORT (every sprite): Texture Type Sprite (2D and UI), Filter Mode Point (no filter), Compression None, Generate Mip Maps off.
Use the 1x files and scale them up in UI with Image > Pixels Per Unit Multiplier, or use the 4x files.

9-SLICE (Sprite Editor, then Image Type = Sliced). Borders in 1x texels (multiply by 4 for the 4x files):
  ui_btn_red / ui_btn_brown / ui_btn_dark / ui_panel : L=R=T=B=2
  ui_slider_track : L=R=T=B=1
Slider: Background = ui_slider_track, Fill = ui_slider_fill, Handle = ui_slider_thumb.
dirt_tile.png tiles seamlessly (26x22) for the menu/pause background.
Text is NOT included: make a TMP font asset from Press Start 2P (Google Fonts).
