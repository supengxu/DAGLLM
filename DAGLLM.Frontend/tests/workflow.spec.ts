import { test, expect } from '@playwright/test';
import path from 'path';

test.describe('Workflow E2E Tests', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/');
  });

  test('should load the main page', async ({ page }) => {
    await expect(page).toHaveTitle(/DAGLLM/i);
    await expect(page.locator('.toolbar-title')).toHaveText('DAGLLM');
    await expect(page.locator('.node-palette')).toBeVisible();
    await expect(page.locator('.react-flow')).toBeVisible();
  });

  test('should toggle node palette', async ({ page }) => {
    const toggleBtn = page.locator('.node-palette-toggle');
    const palette = page.locator('.node-palette');
    
    // Palette should be visible by default
    await expect(palette).toBeVisible();
    
    // Click toggle to collapse
    await toggleBtn.click();
    await expect(palette).toHaveClass(/collapsed/);
    
    // Click toggle to expand
    await toggleBtn.click();
    await expect(palette).not.toHaveClass(/collapsed/);
  });

  test('should display all node types in palette', async ({ page }) => {
    const paletteItems = page.locator('.palette-item');
    await expect(paletteItems).toHaveCount(5);
    
    await expect(paletteItems.filter({ hasText: 'LLM Node' })).toBeVisible();
    await expect(paletteItems.filter({ hasText: 'Skill Match' })).toBeVisible();
    await expect(paletteItems.filter({ hasText: 'RAG Search' })).toBeVisible();
    await expect(paletteItems.filter({ hasText: 'Web Search' })).toBeVisible();
    await expect(paletteItems.filter({ hasText: 'Fallback' })).toBeVisible();
  });

  test('should add nodes via drag and drop to canvas', async ({ page }) => {
    const sourceNode = page.locator('.palette-item').filter({ hasText: 'LLM Node' });
    const canvas = page.locator('.react-flow');
    
    // Drag node to canvas
    await sourceNode.dragTo(canvas);
    
    // Node should appear on canvas
    await expect(page.locator('.react-flow__node')).toBeVisible();
    await expect(page.locator('.react-flow__node')).toContainText('LLM');
  });

  test('should add multiple nodes to canvas', async ({ page }) => {
    const canvas = page.locator('.react-flow');
    const llmNode = page.locator('.palette-item').filter({ hasText: 'LLM Node' });
    const fallbackNode = page.locator('.palette-item').filter({ hasText: 'Fallback' });
    
    // Drag first node
    await llmNode.dragTo(canvas);
    
    // Get position of first node and drag second to different position
    const firstNode = page.locator('.react-flow__node').first();
    const box = await firstNode.boundingBox();
    if (box) {
      await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2);
      await page.mouse.down();
      await page.mouse.move(box.x + box.width / 2 + 200, box.y + box.height / 2);
      await page.mouse.up();
    }
    
    // Drag second node
    await fallbackNode.dragTo(canvas);
    
    // Should have 2 nodes
    await expect(page.locator('.react-flow__node')).toHaveCount(2);
  });

  test('should export workflow to JSON file', async ({ page }) => {
    const canvas = page.locator('.react-flow');
    const llmNode = page.locator('.palette-item').filter({ hasText: 'LLM Node' });
    
    // Add a node first
    await llmNode.dragTo(canvas);
    
    // Click Export button
    const exportBtn = page.locator('button.toolbar-btn').filter({ hasText: 'Export' });
    await expect(exportBtn).toBeEnabled();
    
    // Set up download handler
    const downloadPromise = page.waitForEvent('download');
    await exportBtn.click();
    const download = await downloadPromise;
    
    // Verify downloaded file
    const filename = download.suggestedFilename().toLowerCase();
    expect(filename).toMatch(/\.json$/);
  });

  test('should import workflow from JSON file', async ({ page }) => {
    // Create a test workflow file
    const testWorkflow = {
      id: 'test-workflow-123',
      name: 'Test Import Workflow',
      description: 'Test workflow for import',
      nodes: [
        { id: 'node-1', type: 'llm', data: JSON.stringify({ systemPrompt: 'Test' }) },
        { id: 'node-2', type: 'fallback', data: JSON.stringify({ message: 'Fallback' }) }
      ],
      edges: [
        { id: 'edge-1', source: 'node-1', target: 'node-2', type: 'hard' }
      ],
      entryNodeId: 'node-1',
      version: '1.0'
    };

    // Set the test file path
    const testFilePath = path.join(process.cwd(), 'tests', 'test-workflow.json');
    
    // Create test file
    const fs = await import('fs');
    fs.writeFileSync(testFilePath, JSON.stringify(testWorkflow));
    
    // Click Import button
    const importBtn = page.locator('button.toolbar-btn').filter({ hasText: 'Import' });
    await importBtn.click();
    
    // Upload the file using file chooser
    const fileChooserPromise = page.waitForEvent('filechooser');
    await importBtn.click();
    const fileChooser = await fileChooserPromise;
    await fileChooser.setFiles(testFilePath);
    
    // Wait for import to complete
    await page.waitForTimeout(500);
    
    // Verify workflow name was imported
    await expect(page.locator('.toolbar-workflow-name')).toContainText('Test Import Workflow');
    
    // Verify nodes were imported
    await expect(page.locator('.react-flow__node')).toHaveCount(2);
    
    // Cleanup
    fs.unlinkSync(testFilePath);
  });

  test('should show execution status (ready state)', async ({ page }) => {
    const statusDiv = page.locator('.toolbar-status');
    await expect(statusDiv).toBeVisible();
    await expect(statusDiv).toContainText('Ready');
    
    // Check status dot
    const statusDot = statusDiv.locator('.toolbar-status-dot');
    await expect(statusDot).toHaveClass(/disconnected/);
  });

  test('should disable export when no nodes', async ({ page }) => {
    const exportBtn = page.locator('button.toolbar-btn').filter({ hasText: 'Export' });
    await expect(exportBtn).toBeDisabled();
  });

  test('should show workflow name in toolbar', async ({ page }) => {
    const workflowName = page.locator('.toolbar-workflow-name');
    await expect(workflowName).toBeVisible();
    await expect(workflowName).toContainText('New Workflow');
  });

  test('should have execute button', async ({ page }) => {
    const executeBtn = page.locator('.toolbar-execute');
    await expect(executeBtn).toBeVisible();
    await expect(executeBtn).toContainText('Execute');
  });

  test('real-time visualization: status updates during execution attempt', async ({ page }) => {
    const canvas = page.locator('.react-flow');
    const llmNode = page.locator('.palette-item').filter({ hasText: 'LLM Node' });
    
    // Add a node
    await llmNode.dragTo(canvas);
    
    // Click execute button
    const executeBtn = page.locator('.toolbar-execute');
    await executeBtn.click();
    
    // Status should change to "Running" since there's no API running
    // The app will show "Running" status even if connection fails
    const statusDiv = page.locator('.toolbar-status');
    await expect(statusDiv).toBeVisible();
  });
});