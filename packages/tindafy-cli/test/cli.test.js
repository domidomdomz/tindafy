import assert from "node:assert/strict";
import { describe, it } from "node:test";
import { printHelp, versionCommand } from "../lib/cli.js";

describe("tindafy cli", () => {
  it("prints a semver version", () => {
    let output = "";
    const original = console.log;
    console.log = (value) => {
      output = String(value);
    };
    try {
      versionCommand();
    } finally {
      console.log = original;
    }
    assert.match(output, /^\d+\.\d+\.\d+/);
  });

  it("prints help mentioning health and openapi", () => {
    let output = "";
    const original = console.log;
    console.log = (value) => {
      output += String(value);
    };
    try {
      printHelp();
    } finally {
      console.log = original;
    }
    assert.match(output, /tindafy health/);
    assert.match(output, /tindafy openapi/);
  });
});
