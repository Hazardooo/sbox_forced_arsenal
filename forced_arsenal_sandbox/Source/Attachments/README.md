# Съёмные модули Forced Arsenal

Оба исходника используют метры, ось +X направлена вперёд. Коллекция 01 содержит модель с упакованными картами цвета, шероховатости и нормалей 2048×2048. Studio содержит четыре камеры и свет.

- **reflex.blend** (Mid-Poly, 5 464 tris). Ориентир формы — [EOTECH EXPS3](https://www.eotechinc.com/media/documents/operator_manuals/EOTECH_HWS_Manual_EXPS3_XE1974_RevC.pdf), 96,5 × 58,4 × 73,7 мм. Игровая версия адаптирована под планку. Начало координат находится на Rail, центр окна на 1,88 дюйма выше него (ArsenalWeapon). Для стекла используется существующий optic_lens.vmat. Точку рисует ArsenalSlots.
- **suppressor.blend** (Mid-Poly, 4 820 tris). Ориентир силуэта — [SOCOM556-RC2](https://www.silentrics.com/suppressors/surefire-socom556-rc2-2/), 6,4 × 1,5 дюйма. Ось совпадает с Muzzle. Вынос торца на 5,94 дюйма соответствует ArsenalMount.Fit.

Из корня аддона запустите `blender -b --factory-startup --python-exit-code 1 -P Source/Attachments/export.py`. Для проверки одной модели без замены рабочего FBX добавьте `-- <каталог> reflex` или `-- <каталог> suppressor`. Скрипт проверяет упаковку карт и имена материалов по VMDL. После изменения запечённых текстур обновите также TGA в `Assets/materials/forced_finish/<модуль>/`.

