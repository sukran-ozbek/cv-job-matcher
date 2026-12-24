/** Mirrors the API's JSON. */
export interface MatchResult {
  score: number;
  summary: string;
  matchedSkills: string[];
  missingSkills: string[];
  suggestions: string[];
}

export type MatchSource = 'claude' | 'mock';

export interface MatchResponse {
  source: MatchSource;
  result: MatchResult;
  remainingToday: number | null;
}

export interface Status {
  mode: 'live' | 'mock';
  model: string | null;
  minInputChars: number;
  maxInputChars: number;
  dailyLimitPerVisitor: number | null;
  remainingToday: number | null;
}

export interface Sample {
  id: string;
  title: string;
  description: string;
  cv: string;
  job: string;
}

export type Verdict = 'strong' | 'partial' | 'weak';

/** The same bands the prompt gives the model: 80+ strong, 50-79 partial, below 50 weak. */
export function verdictFor(score: number): Verdict {
  if (score >= 80) return 'strong';
  if (score >= 50) return 'partial';
  return 'weak';
}

export const verdictLabels: Record<Verdict, string> = {
  strong: 'Strong match',
  partial: 'Partial match',
  weak: 'Weak match',
};
