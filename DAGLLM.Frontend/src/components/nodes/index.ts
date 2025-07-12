export { NodeCard } from './NodeCard';
export type { NodeCardData } from './NodeCard';
export { LlmNode } from './LlmNode';
export { SkillMatchNode } from './SkillMatchNode';
export { RagSearchNode } from './RagSearchNode';
export { WebSearchNode } from './WebSearchNode';
export { FallbackNode } from './FallbackNode';

import type { NodeTypes } from '@xyflow/react';
import { LlmNode } from './LlmNode';
import { SkillMatchNode } from './SkillMatchNode';
import { RagSearchNode } from './RagSearchNode';
import { WebSearchNode } from './WebSearchNode';
import { FallbackNode } from './FallbackNode';

export const nodeTypes: NodeTypes = {
  llm: LlmNode,
  skillmatch: SkillMatchNode,
  ragsearch: RagSearchNode,
  websearch: WebSearchNode,
  fallback: FallbackNode,
};

export default nodeTypes;
