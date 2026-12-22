/** RFC 7807 / 9457-shaped problem bodies for public agentic HTTP errors. */

export type PublicProblem = {
  type: string;
  title: string;
  status: number;
  detail: string;
  code: string;
  resolution: string;
};

export function publicProblemJson(problem: PublicProblem): string {
  return `${JSON.stringify(problem)}\n`;
}

export function notFoundProblem(): PublicProblem {
  return {
    type: "https://httpstatuses.com/404",
    title: "Not Found",
    status: 404,
    detail: "This path is not a Tindafy public page.",
    code: "http.not_found",
    resolution:
      "Open /developers for the Tindafy API portal, /openapi.json for the HTTP contract, or /llms.txt for agent orientation.",
  };
}

export function notAcceptableProblem(): PublicProblem {
  return {
    type: "https://httpstatuses.com/406",
    title: "Not Acceptable",
    status: 406,
    detail: "No representation matches the Accept header for this public route.",
    code: "http.not_acceptable",
    resolution:
      "Request text/html or text/markdown for public pages. For API errors use application/json or application/problem+json against /api/* (see /openapi.json).",
  };
}
