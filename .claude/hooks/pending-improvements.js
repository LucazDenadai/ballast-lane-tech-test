// PreToolUse hook (matcher: Agent). Before ticket-implementer starts, asks the
// developer to confirm when .claude/improvements/ holds pending items.
// Warns, never blocks: the developer decides case by case. Fails open.
const fs = require('fs');
const path = require('path');

let raw = '';
process.stdin.on('data', (chunk) => (raw += chunk));
process.stdin.on('end', () => {
  try {
    const input = JSON.parse(raw);
    if (input.tool_input?.subagent_type !== 'ticket-implementer') return;

    const pending = fs
      .readdirSync(path.join(__dirname, '..', 'improvements'))
      .filter((f) => f.endsWith('.md') && f.toLowerCase() !== 'readme.md');
    if (pending.length === 0) return;

    const list = pending.map((f) => `.claude/improvements/${f}`).join(', ');
    process.stdout.write(
      JSON.stringify({
        hookSpecificOutput: {
          hookEventName: 'PreToolUse',
          permissionDecision: 'ask',
          permissionDecisionReason: `${pending.length} pending agent improvement(s): ${list}. Discuss them before running ticket-implementer again?`,
          additionalContext: `Pending agent improvements: ${list}. Offer to discuss them with the developer.`,
        },
      }),
    );
  } catch (err) {
    process.stderr.write(`pending-improvements hook skipped: ${err.message}\n`);
  }
});
