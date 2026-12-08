# Presentation slides

`task-board.pdf` is the deck for the live presentation; `index.html` is its source (16 slides of 1280×720). The talk track and demo commands are in [`../presentation.md`](../presentation.md).

Rebuild the PDF after editing `index.html`, from the repository root (Git Bash on Windows; on macOS or Linux use your Chrome or Edge binary):

```bash
"/c/Program Files/Google/Chrome/Application/chrome.exe" --headless=new --no-pdf-header-footer   --print-to-pdf="$(pwd -W)/docs/slides/task-board.pdf" "file:///$(pwd -W)/docs/slides/index.html"
```

Preview a single slide in the browser with `index.html#5`.
