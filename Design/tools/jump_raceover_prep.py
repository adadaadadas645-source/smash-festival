"""jump_raceover_scene: the Race Over card's scene cut out of the user's reference (Design/ZiplamaYarisi/21_race_over_ref.png),
the sad seagull in its lifebuoy with the prize arch behind, from the frame's gold rim on the left to the one on the right and
down to the cream box (not its gold rim), doubled and sharpened."""
from PIL import Image, ImageFilter
ref = Image.open('Design/ZiplamaYarisi/21_race_over_ref.png').convert('RGB')
c = ref.crop((50, 455, 800, 1025)).resize((750 * 2, 570 * 2), Image.LANCZOS)   # stops above the reference's cream box rim
c.filter(ImageFilter.UnsharpMask(radius=2, percent=90, threshold=2)).save('Assets/BoomSmash/JumpRace/Resources/UI/Festival/jump_raceover_scene.png')
