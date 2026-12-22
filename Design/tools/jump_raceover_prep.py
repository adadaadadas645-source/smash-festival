"""jump_raceover_scene: the Race Over card's scene cut out of the user's reference (Design/ZiplamaYarisi/21_race_over_ref.png),
the sad seagull in its lifebuoy with the prize arch behind, doubled and sharpened."""
from PIL import Image, ImageFilter
ref = Image.open('Design/ZiplamaYarisi/21_race_over_ref.png').convert('RGB')
c = ref.crop((48, 455, 802, 1025)).resize((754 * 2, 570 * 2), Image.LANCZOS)
c.filter(ImageFilter.UnsharpMask(radius=2, percent=90, threshold=2)).save('Assets/BoomSmash/JumpRace/Resources/UI/Festival/jump_raceover_scene.png')
