/** RFC 7807 ProblemDetails as returned by the API (docs/API.md section 7). */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  traceId?: string;
  /** Present on validation errors (ValidationProblemDetails). */
  errors?: Record<string, string[]>;
}
