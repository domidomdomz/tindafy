import openapi from "../../../public/openapi.json";

type JsonObject = Record<string, unknown>;

export type ApiOperation = {
  operationId: string;
  method: string;
  path: string;
  summary: string;
};

export type ApiOperationDetail = ApiOperation & {
  description: string;
  parameters: JsonObject[];
  requestBodySchema: JsonObject | null;
  responses: Record<string, string>;
};

const document = openapi as unknown as JsonObject;
const METHODS = new Set(["get", "post", "put", "patch", "delete"]);
const MAX_REF_DEPTH = 6;

function asObject(value: unknown): JsonObject {
  return typeof value === "object" && value !== null && !Array.isArray(value)
    ? (value as JsonObject)
    : {};
}

/** Inline local `$ref`s so tool results are self-contained. */
function resolveRefs(value: unknown, depth = 0): unknown {
  if (Array.isArray(value)) return value.map((entry) => resolveRefs(entry, depth));
  if (typeof value !== "object" || value === null) return value;

  const node = value as JsonObject;
  if (typeof node.$ref === "string") {
    if (depth >= MAX_REF_DEPTH || !node.$ref.startsWith("#/")) return {};
    const target = node.$ref
      .slice(2)
      .split("/")
      .reduce<unknown>(
        (current, key) => asObject(current)[key.replaceAll("~1", "/").replaceAll("~0", "~")],
        document,
      );
    return resolveRefs(target, depth + 1);
  }
  return Object.fromEntries(
    Object.entries(node).map(([key, entry]) => [key, resolveRefs(entry, depth)]),
  );
}

const operations = Object.entries(asObject(document.paths)).flatMap(([path, item]) =>
  Object.entries(asObject(item))
    .filter(([method]) => METHODS.has(method))
    .map(([method, raw]) => {
      const node = asObject(raw);
      return {
        node,
        operation: {
          operationId: String(node.operationId),
          method: method.toUpperCase(),
          path,
          summary: String(node.summary ?? ""),
        },
      };
    }),
);

export function searchOperations(query: string, limit: number): ApiOperation[] {
  const terms = query.toLowerCase().split(/\s+/).filter(Boolean);
  return operations
    .filter(({ operation }) => {
      const haystack = Object.values(operation).join(" ").toLowerCase();
      return terms.every((term) => haystack.includes(term));
    })
    .slice(0, limit)
    .map(({ operation }) => operation);
}

export function findOperation(operationId: string): ApiOperationDetail | null {
  const match = operations.find(({ operation }) => operation.operationId === operationId);
  if (!match) return null;

  const { node, operation } = match;
  const content = asObject(asObject(resolveRefs(node.requestBody)).content);
  const schema = asObject(content["application/json"]).schema;
  return {
    ...operation,
    description: String(node.description ?? ""),
    parameters: (Array.isArray(node.parameters) ? node.parameters : []).map((parameter) =>
      asObject(resolveRefs(parameter)),
    ),
    requestBodySchema: schema === undefined ? null : asObject(schema),
    responses: Object.fromEntries(
      Object.entries(asObject(node.responses)).map(([status, response]) => [
        status,
        String(asObject(response).description ?? ""),
      ]),
    ),
  };
}
