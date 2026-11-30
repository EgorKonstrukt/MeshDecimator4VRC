# Как опубликовать пакет (один раз, ~15 минут)
# How to publish the package (once, ~15 minutes)

## RU

1. Создай пустой репозиторий на GitHub, например `MeshDecimator4VRC`.
2. Запушь этот проект:
   `git init` (уже сделано), `git remote add origin <url>`, `git push -u origin main`
3. Собери zip пакета: упакуй СОДЕРЖИМОЕ корня репозитория
   (`package.json`, `Runtime/`, `Editor/`, `README.md`, `LICENSE`,
   `THIRD-PARTY-NOTICES.md`) в файл `com.zarrakun.meshdecimator-1.0.0.zip`
   так, чтобы `package.json` лежал в корне архива.
4. Создай GitHub Release `v1.0.0`, прикрепи zip.
5. Посчитай SHA256 zip-архива:
   `certutil -hashfile com.zarrakun.meshdecimator-1.0.0.zip SHA256`
6. Скопируй `Docs/listing.template.json` в `Docs/listing.json`,
   замени `YOUR_GITHUB_USER` на свой ник и вставь SHA256.
   Закоммить и запушь.
7. В VCC: Settings → Packages → Add Repository → вставь URL:
   `https://raw.githubusercontent.com/<ник>/MeshDecimator4VRC/main/Docs/listing.json`
8. В проекте: Manage Project → VRChat Mesh Decimator → Install.
9. Новая версия: подними `version` в `package.json`, повтори шаги 3–4,
   добавь блок версии в `listing.json`.

Проверка перед релизом: открой окно Tools → VRChat Mesh Decimator
в чистом проекте, прогони сканирование и оптимизацию на тестовом аватаре.

## EN

1. Create an empty GitHub repo, e.g. `MeshDecimator4VRC`.
2. Push this project:
   `git init` (already done), `git remote add origin <url>`, `git push -u origin main`
3. Build the package zip: pack the repo ROOT contents
   (`package.json`, `Runtime/`, `Editor/`, `README.md`, `LICENSE`,
   `THIRD-PARTY-NOTICES.md`) into `com.zarrakun.meshdecimator-1.0.0.zip`
   so that `package.json` sits at the archive root.
4. Create GitHub Release `v1.0.0`, attach the zip.
5. Compute the zip SHA256:
   `certutil -hashfile com.zarrakun.meshdecimator-1.0.0.zip SHA256`
6. Copy `Docs/listing.template.json` to `Docs/listing.json`,
   replace `YOUR_GITHUB_USER` with your name, paste the SHA256.
   Commit and push.
7. In VCC: Settings → Packages → Add Repository → paste URL:
   `https://raw.githubusercontent.com/<name>/MeshDecimator4VRC/main/Docs/listing.json`
8. In project: Manage Project → VRChat Mesh Decimator → Install.
9. New version: bump `version` in `package.json`, repeat steps 3–4,
   add a version block to `listing.json`.

Pre-release check: open Tools → VRChat Mesh Decimator in a clean
project, run scan + optimize on a test avatar.
