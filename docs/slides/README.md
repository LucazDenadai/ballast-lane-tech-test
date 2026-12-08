# Presentation slides

`task-board.pdf` is the deck for the live presentation; `index.html` is its source (16 slides of 1280×720). The talk track and demo commands are in [`../presentation.md`](../presentation.md).

Rebuild the PDF after editing `index.html` (Chrome or Edge, from the repository root):

```bash
chrome --headless=new --no-pdf-header-footer --print-to-pdf=docs/slides/task-board.pdf docs/slides/index.html
```

Preview a single slide in the browser with `index.html#5`.
