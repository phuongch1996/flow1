// Split queue blocks in levels 1-5 without discarding any colour units.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..');
const directory = path.join(root, 'Assets', 'StreamingAssets', 'Levels');
const backupDirectory = path.join(root, 'Research', 'Backups', 'early-level-max10');
const limit = 10;

function colourTotals(blocks, top = false) {
    const totals = {};
    for (const block of blocks) {
        if (top && block.class === 'WallTopBlockDef') continue;
        const colour = top ? block.data.colorId : block.data.colorID;
        totals[colour] = (totals[colour] || 0) + (top ? 1 : block.data.unitCount);
    }
    return totals;
}

function unitSequence(blocks) {
    return blocks.flatMap(block => Array(block.data.unitCount).fill(block.data.colorID));
}

const plans = [];
for (const variant of ['A', 'B', 'C']) {
    for (let number = 1; number <= 5; number++) {
        const filename = `${variant}_level_${String(number).padStart(3, '0')}.json`;
        const target = path.join(directory, filename);
        const original = fs.readFileSync(target);
        const level = JSON.parse(original.toString('utf8').replace(/^\uFEFF/, ''));
        const oldBlocks = level.queueGrid.initialBlocks;
        const otherData = JSON.stringify({ ...level, queueGrid: null });
        const expectedTotals = colourTotals(oldBlocks);
        assert.deepEqual(expectedTotals, colourTotals(level.topGrid.blocks, true), filename);

        const newBlocks = [];
        let rows = 0;
        for (let column = 0; column < level.queueGrid.columns; column++) {
            const line = oldBlocks
                .filter(block => block.data.gridPosition.x === column)
                .sort((a, b) => a.data.gridPosition.y - b.data.gridPosition.y ||
                    (a.data.linkOrder || 0) - (b.data.linkOrder || 0));
            const splitLine = [];
            for (const block of line) {
                assert.equal(block.class, 'NormalQueueBlockDef', filename);
                assert.ok(!block.data.linkGroupId && !block.data.pipeBlocks?.length, filename);
                assert.ok(Number.isInteger(block.data.unitCount) && block.data.unitCount > 0, filename);
                for (let remaining = block.data.unitCount; remaining > 0; remaining -= limit) {
                    const copy = JSON.parse(JSON.stringify(block));
                    copy.data.unitCount = Math.min(limit, remaining);
                    copy.data.gridPosition = { x: column, y: splitLine.length };
                    splitLine.push(copy);
                }
            }
            // Preserve the complete unit/colour order inside each queue column.
            assert.deepEqual(unitSequence(splitLine), unitSequence(line), filename);
            newBlocks.push(...splitLine);
            rows = Math.max(rows, splitLine.length);
        }

        assert.equal(newBlocks.reduce((n, b) => n + b.data.unitCount, 0),
            oldBlocks.reduce((n, b) => n + b.data.unitCount, 0), filename);
        assert.deepEqual(colourTotals(newBlocks), expectedTotals, filename);
        assert.ok(newBlocks.every(b => b.data.unitCount >= 1 && b.data.unitCount <= limit), filename);
        level.queueGrid.initialBlocks = newBlocks;
        level.queueGrid.rows = rows;
        assert.equal(JSON.stringify({ ...level, queueGrid: null }), otherData, filename);

        // Keep the existing compact/indented style; save original bytes before changes.
        const indent = /\r?\n\s+"/.test(original.toString('utf8')) ? 2 : undefined;
        const updated = JSON.stringify(level, null, indent) + '\n';
        plans.push({ filename, target, original, updated, level, oldCount: oldBlocks.length });
    }
}

// All plans must pass validation before any level is written.
fs.mkdirSync(backupDirectory, { recursive: true });
for (const plan of plans) {
    const backup = path.join(backupDirectory, plan.filename);
    if (!fs.existsSync(backup)) fs.writeFileSync(backup, plan.original);
    fs.writeFileSync(plan.target, plan.updated, 'utf8');
    const saved = JSON.parse(fs.readFileSync(plan.target, 'utf8'));
    assert.deepEqual(saved, plan.level, plan.filename);
    console.log(`${plan.filename}: ${plan.oldCount} -> ${saved.queueGrid.initialBlocks.length} blocks, max 10`);
}
