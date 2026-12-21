/**
 * ESLint rules for Dataverse client scripting and query construction in
 * ALM4Dataverse recommended static analysis.
 *
 * Query-string rules target string construction rather than ESLint's full
 * data-flow graph because Power Platform scripts usually assemble FetchXML and
 * OData literals with template strings or concatenation. The remaining rules
 * analyse local syntax patterns for client calls, form null guards and
 * environment-specific identifiers.
 */

const FETCHXML_MARKERS = /(?:<fetch[\s>]|<\/fetch\s*>|\?fetchxml=|<entity[\s>]|<attribute[\s>]|<condition[\s>]|<filter[\s>]|<link-entity[\s>])/i;
const ODATA_MARKERS = /(?:\$filter\b|\$orderby\b|\$select\b|\$expand\b|\$apply\b|\$top\b|\/_api\/|\/api\/data\/)/i;
const NUMERIC_COERCIONS = new Set(['Boolean', 'Number', 'parseFloat', 'parseInt']);
const XRM_WEBAPI_METHODS = new Set([
    'retrieveRecord',
    'retrieveMultipleRecords',
    'createRecord',
    'updateRecord',
    'deleteRecord',
    'execute',
    'executeMultiple',
]);
const ITERATION_CALLBACK_METHODS = new Set([
    'forEach',
    'map',
    'filter',
    'reduce',
    'reduceRight',
    'some',
    'every',
    'find',
    'findIndex',
    'flatMap',
    'sort',
]);
const FORM_CONTEXT_METHODS = new Set(['getAttribute', 'getControl']);
const GUID_PATTERN = /^\{?[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\}?$/i;

/** @param {any} node */
function unwrapExpression(node) {
    let current = node;
    while (
        current &&
        (current.type === 'ChainExpression' ||
            current.type === 'TSAsExpression' ||
            current.type === 'TSTypeAssertion' ||
            current.type === 'TSNonNullExpression')
    ) {
        current = current.expression;
    }
    return current;
}

/** @param {any} node */
function getMemberChain(node) {
    const parts = [];
    let current = unwrapExpression(node);
    while (current && current.type === 'MemberExpression') {
        if (current.computed || !current.property || current.property.type !== 'Identifier') {
            return null;
        }
        parts.unshift(current.property.name);
        current = unwrapExpression(current.object);
    }
    if (current && current.type === 'Identifier') {
        parts.unshift(current.name);
        return parts;
    }
    return null;
}

/** @param {any} node */
function getXrmMethodCall(node) {
    if (!node || node.type !== 'CallExpression') return null;
    const parts = getMemberChain(node.callee);
    if (!parts || parts[0] !== 'Xrm' || parts[1] !== 'WebApi' || parts.length < 3) return null;
    const method = parts[parts.length - 1];
    if (!XRM_WEBAPI_METHODS.has(method)) return null;
    if (parts.length === 4 && parts[2] !== 'online' && parts[2] !== 'offline') return null;
    if (parts.length > 4) return null;
    return method;
}

/** @param {any} node */
function isCallTo(node, methodNames) {
    if (!node || node.type !== 'CallExpression') return false;
    const callee = unwrapExpression(node.callee);
    if (!callee) return false;
    if (callee.type === 'Identifier') return methodNames.has(callee.name);
    if (callee.type === 'MemberExpression' && !callee.computed && callee.property && callee.property.type === 'Identifier') {
        return methodNames.has(callee.property.name);
    }
    return false;
}

/** @param {any} node */
function containsNode(ancestor, descendant) {
    let current = descendant;
    while (current) {
        if (current === ancestor) return true;
        current = current.parent;
    }
    return false;
}

/** @param {any} node */
function isIterationCallbackFunction(node) {
    if (!node || !node.parent || node.parent.type !== 'CallExpression') return false;
    if (!node.parent.arguments || !node.parent.arguments.includes(node)) return false;
    const callee = unwrapExpression(node.parent.callee);
    if (!callee || callee.type !== 'MemberExpression' || callee.computed) return false;
    return Boolean(callee.property && callee.property.type === 'Identifier' && ITERATION_CALLBACK_METHODS.has(callee.property.name));
}

/** @param {any} node */
function getAncestorLoop(node) {
    let current = node.parent;
    while (current) {
        if (
            current.type === 'ForStatement' ||
            current.type === 'ForInStatement' ||
            current.type === 'ForOfStatement' ||
            current.type === 'WhileStatement' ||
            current.type === 'DoWhileStatement'
        ) {
            return current;
        }
        if (current.type === 'FunctionDeclaration' || current.type === 'FunctionExpression' || current.type === 'ArrowFunctionExpression') {
            if (!isIterationCallbackFunction(current)) return null;
        }
        current = current.parent;
    }
    return null;
}

/** @param {any} node */
function getAncestorIterationCallback(node) {
    let current = node.parent;
    while (current) {
        if (current.type === 'ArrowFunctionExpression' || current.type === 'FunctionExpression') {
            if (isIterationCallbackFunction(current)) return current;
            return null;
        }
        if (current.type === 'FunctionDeclaration') return null;
        current = current.parent;
    }
    return null;
}

/** @param {(kind: 'fetchxml' | 'odata') => import('eslint').Rule.RuleModule} kind */
function createRule(kind) {
    const isFetchXml = kind === 'fetchxml';
    const defaultSanitizers = isFetchXml
        ? ['encodeXml', 'escapeFetchXml', 'escapeFetchXmlValue', 'escapeXml']
        : ['encodeOData', 'escapeOData', 'escapeODataString', 'escapeODataValue'];

    return {
        meta: {
            type: 'problem',
            docs: {
                description: isFetchXml
                    ? 'Disallow dynamic values interpolated into FetchXML query strings without escaping.'
                    : 'Disallow dynamic values interpolated into OData query strings without escaping.',
            },
            schema: [
                {
                    type: 'object',
                    properties: {
                        sanitizers: {
                            type: 'array',
                            items: { type: 'string' },
                            uniqueItems: true,
                        },
                    },
                    additionalProperties: false,
                },
            ],
            messages: {
                unsafeFetchXml: 'Avoid interpolating dynamic values into FetchXML without escaping. XML-escape string values, validate entity, attribute and operator names against an allowlist, or use fixed queries. Wrap trusted escaping helpers in a named sanitizer.',
                unsafeOData: 'Avoid interpolating dynamic values into OData query options without escaping. Double single quotes and URL-encode string values, validate table and column names against an allowlist, or use fixed queries. Wrap trusted escaping helpers in a named sanitizer.',
            },
        },
        create(context) {
            const options = (context.options && context.options[0]) || {};
            const sanitizers = new Set(
                Array.isArray(options.sanitizers) && options.sanitizers.length > 0
                    ? options.sanitizers
                    : defaultSanitizers,
            );

            function staticString(node) {
                if (!node) return null;
                if (node.type === 'Literal' && typeof node.value === 'string') return node.value;
                if (node.type === 'TemplateLiteral' && (!node.expressions || node.expressions.length === 0)) {
                    return (node.quasis || [])
                        .map((quasi) => (quasi.value && (quasi.value.cooked ?? quasi.value.raw)) || '')
                        .join('');
                }
                if (node.type === 'BinaryExpression' && node.operator === '+') {
                    const left = staticString(node.left);
                    const right = staticString(node.right);
                    if (left !== null && right !== null) return left + right;
                }
                return null;
            }

            function calleeName(callee) {
                if (!callee) return null;
                if (callee.type === 'Identifier') return callee.name;
                if (callee.type === 'MemberExpression' && !callee.computed && callee.property && callee.property.type === 'Identifier') {
                    return callee.property.name;
                }
                return null;
            }

            function isSafeValue(node) {
                if (!node) return true;
                if (staticString(node) !== null) return true;
                if (node.type === 'TSAsExpression' || node.type === 'TSTypeAssertion' || node.type === 'TSNonNullExpression' || node.type === 'ChainExpression') {
                    return isSafeValue(node.expression);
                }
                if (node.type === 'CallExpression') {
                    const name = calleeName(node.callee);
                    return Boolean(name && (sanitizers.has(name) || NUMERIC_COERCIONS.has(name)));
                }
                if (node.type === 'ConditionalExpression') {
                    return isSafeValue(node.consequent) && isSafeValue(node.alternate);
                }
                if (node.type === 'LogicalExpression') {
                    return isSafeValue(node.left) && isSafeValue(node.right);
                }
                return false;
            }

            function collectParts(node, parts) {
                if (!node) return;
                if (node.type === 'BinaryExpression' && node.operator === '+') {
                    collectParts(node.left, parts);
                    collectParts(node.right, parts);
                    return;
                }
                if (
                    node.type === 'CallExpression' &&
                    node.callee &&
                    node.callee.type === 'MemberExpression' &&
                    !node.callee.computed &&
                    node.callee.property &&
                    node.callee.property.type === 'Identifier' &&
                    node.callee.property.name === 'concat'
                ) {
                    collectParts(node.callee.object, parts);
                    for (const argument of node.arguments || []) collectParts(argument, parts);
                    return;
                }
                if (node.type === 'TemplateLiteral') {
                    const quasis = node.quasis || [];
                    const expressions = node.expressions || [];
                    for (let index = 0; index < quasis.length; index += 1) {
                        const quasi = quasis[index];
                        parts.push({
                            type: 'static',
                            value: (quasi.value && (quasi.value.cooked ?? quasi.value.raw)) || '',
                        });
                        if (index < expressions.length) parts.push({ type: 'dynamic', node: expressions[index] });
                    }
                    return;
                }
                const constant = staticString(node);
                if (constant !== null) {
                    parts.push({ type: 'static', value: constant });
                    return;
                }
                parts.push({ type: 'dynamic', node });
            }

            function reportIfUnsafe(node, parts) {
                const staticText = parts.filter((part) => part.type === 'static').map((part) => part.value).join('');
                const markerPattern = isFetchXml ? FETCHXML_MARKERS : ODATA_MARKERS;
                if (!markerPattern.test(staticText)) return;
                const dynamicParts = parts.filter((part) => part.type === 'dynamic');
                if (dynamicParts.length === 0) return;
                if (dynamicParts.every((part) => isSafeValue(part.node))) return;
                context.report({
                    node,
                    messageId: isFetchXml ? 'unsafeFetchXml' : 'unsafeOData',
                });
            }

            return {
                TemplateLiteral(node) {
                    if (!node.expressions || node.expressions.length === 0) return;
                    if (node.parent && node.parent.type === 'BinaryExpression' && node.parent.operator === '+') return;
                    const parts = [];
                    collectParts(node, parts);
                    reportIfUnsafe(node, parts);
                },
                BinaryExpression(node) {
                    if (node.operator !== '+') return;
                    if (node.parent && node.parent.type === 'BinaryExpression' && node.parent.operator === '+') return;
                    const parts = [];
                    collectParts(node, parts);
                    reportIfUnsafe(node, parts);
                },
                CallExpression(node) {
                    if (!node.callee || node.callee.type !== 'MemberExpression') return;
                    if (node.callee.computed || !node.callee.property || node.callee.property.type !== 'Identifier') return;
                    if (node.callee.property.name !== 'concat') return;
                    const parent = node.parent;
                    if (
                        parent &&
                        parent.type === 'MemberExpression' &&
                        parent.object === node &&
                        !parent.computed &&
                        parent.property &&
                        parent.property.type === 'Identifier' &&
                        parent.property.name === 'concat' &&
                        parent.parent &&
                        parent.parent.type === 'CallExpression' &&
                        parent.parent.callee === parent
                    ) {
                        return;
                    }
                    const parts = [];
                    collectParts(node.callee.object, parts);
                    for (const argument of node.arguments || []) collectParts(argument, parts);
                    reportIfUnsafe(node, parts);
                },
            };
        },
    };
}

function createNoQueryInLoopRule() {
    return {
        meta: {
            type: 'problem',
            docs: {
                description: 'Disallow Xrm.WebApi calls inside loops or iteration callbacks that cause N+1 requests.',
            },
            schema: [],
            messages: {
                queryInLoop: 'Avoid Xrm.WebApi.{{ method }} inside a loop or iteration callback; fetch the records in one query and look them up in memory.',
            },
        },
        create(context) {
            return {
                CallExpression(node) {
                    const method = getXrmMethodCall(node);
                    if (!method) return;

                    const loop = getAncestorLoop(node);
                    if (loop) {
                        if (method === 'retrieveMultipleRecords') {
                            const text = context.sourceCode.getText(loop);
                            if (/nextLink|fetchXmlPagingCookie|pagingCookie/i.test(text)) return;
                        }
                        context.report({ node, messageId: 'queryInLoop', data: { method } });
                        return;
                    }

                    if (getAncestorIterationCallback(node)) {
                        context.report({ node, messageId: 'queryInLoop', data: { method } });
                    }
                },
            };
        },
    };
}

function isLeadingWildcard(value) {
    if (!value) return false;
    let candidate = value;
    if (candidate[0] === '-' || candidate[0] === "'") candidate = candidate.slice(1);
    if (!candidate) return false;
    if (candidate[0] === '%' || candidate[0] === '_') return true;
    return candidate.length >= 2 && candidate[0] === '[' && (candidate[1] === '^' || candidate[1] === '!');
}

function findLeadingWildcardPattern(text) {
    if (!text || typeof text !== 'string') return null;

    if (text.includes('<condition')) {
        const tagPattern = /<condition\b[^>]*>/gi;
        let tagMatch;
        while ((tagMatch = tagPattern.exec(text)) !== null) {
            const attributes = {};
            const attributePattern = /([a-z][a-z0-9-]*)\s*=\s*(['"])(.*?)\2/gi;
            let attributeMatch;
            while ((attributeMatch = attributePattern.exec(tagMatch[0])) !== null) {
                attributes[attributeMatch[1].toLowerCase()] = attributeMatch[3];
            }
            const operator = (attributes.operator || '').toLowerCase();
            const value = attributes.value || '';
            if ((operator === 'ends-with' || operator === 'not-end-with') && value.length > 0) {
                return `${operator} '${value}'`;
            }
            if ((operator === 'like' || operator === 'not-like') && isLeadingWildcard(value)) {
                return `${operator} '${value}'`;
            }
        }
    }

    const odataPattern = /\b(startswith|endswith|contains|substringof)\s*\(\s*[^,()]+,\s*'(?<value>[^']*)'/gi;
    let match;
    while ((match = odataPattern.exec(text)) !== null) {
        const fn = match[1].toLowerCase();
        const value = match.groups.value || '';
        if ((fn === 'endswith' && value.length > 0) || isLeadingWildcard(value)) {
            return `${fn}('${value}')`;
        }
    }

    return null;
}

function createNoLeadingWildcardFilterRule() {
    return {
        meta: {
            type: 'problem',
            docs: {
                description: 'Disallow leading wildcard filter values in FetchXML and OData query strings.',
            },
            schema: [],
            messages: {
                leadingWildcard: "Avoid leading wildcard filter '{{ pattern }}'; it prevents index use and is throttled by Dataverse.",
            },
        },
        create(context) {
            function checkNode(node, text) {
                const pattern = findLeadingWildcardPattern(text);
                if (pattern) {
                    context.report({ node, messageId: 'leadingWildcard', data: { pattern } });
                }
            }

            return {
                Literal(node) {
                    if (typeof node.value === 'string') checkNode(node, node.value);
                },
                TemplateLiteral(node) {
                    const text = node.quasis
                        .map((quasi) => (quasi.value && (quasi.value.cooked ?? quasi.value.raw)) || '')
                        .join('${}');
                    checkNode(node, text);
                },
            };
        },
    };
}

function staticQueryText(node) {
    if (!node) return null;
    const current = unwrapExpression(node);
    if (current.type === 'Literal') {
        return typeof current.value === 'string' ? current.value : null;
    }
    if (current.type === 'TemplateLiteral') {
        return current.quasis
            .map((quasi) => (quasi.value && (quasi.value.cooked ?? quasi.value.raw)) || '')
            .join('');
    }
    if (current.type === 'BinaryExpression' && current.operator === '+') {
        const left = staticQueryText(current.left);
        const right = staticQueryText(current.right);
        if (left === null && right === null) return null;
        return (left || '') + (right || '');
    }
    return null;
}

function createRequireQuerySelectRule() {
    const odataSelect = /(?:^|[?&])(?:%24|\$)select=/i;
    const odataAll = /(?:^|[?&])(?:%24|\$)select=(?:\*|%2a)(?:&|$)/i;
    const odataEmpty = /(?:^|[?&])(?:%24|\$)select=(?:&|$)/i;

    return {
        meta: {
            type: 'problem',
            docs: {
                description: 'Require $select or explicit FetchXML attributes in Xrm.WebApi retrieve calls.',
            },
            schema: [],
            messages: {
                missingSelect: 'Use the $select query option in Xrm.WebApi.{{ method }} and request only the columns you need.',
                allColumns: 'Do not use $select=* in Xrm.WebApi.{{ method }}; list the columns you need.',
                fetchAllAttributes: 'Do not select all attributes in FetchXML passed to Xrm.WebApi.{{ method }}; list the required <attribute> elements.',
            },
        },
        create(context) {
            return {
                CallExpression(node) {
                    const method = getXrmMethodCall(node);
                    if (method !== 'retrieveRecord' && method !== 'retrieveMultipleRecords') return;

                    const optionsIndex = method === 'retrieveRecord' ? 2 : 1;
                    const argument = node.arguments[optionsIndex];
                    if (!argument || argument.type === 'Identifier' && argument.name === 'undefined' || argument.type === 'Literal' && argument.value === null) {
                        context.report({ node, messageId: 'missingSelect', data: { method } });
                        return;
                    }

                    const text = staticQueryText(argument);
                    if (text === null) return;

                    if (/<fetch\b|fetchXml=/i.test(text)) {
                        if (/<all-attributes\b/i.test(text)) {
                            context.report({ node, messageId: 'fetchAllAttributes', data: { method } });
                            return;
                        }
                        if (/<fetch\b/i.test(text) && !/<attribute\b/i.test(text)) {
                            context.report({ node, messageId: 'fetchAllAttributes', data: { method } });
                        }
                        return;
                    }

                    if (odataAll.test(text)) {
                        context.report({ node, messageId: 'allColumns', data: { method } });
                    } else if (!odataSelect.test(text) || odataEmpty.test(text)) {
                        context.report({ node, messageId: 'missingSelect', data: { method } });
                    }
                },
            };
        },
    };
}

function isFormContextReceiver(receiverNode, callNode) {
    const receiver = unwrapExpression(receiverNode);
    if (!receiver) return false;

    if (receiver.type === 'Identifier') {
        if (/formcontext|formctx|^fc$/i.test(receiver.name)) return true;
        const name = receiver.name;
        const scope = getFunctionScope(callNode);
        if (!scope) return false;
        let found = false;
        function visit(node) {
            if (!node || found) return;
            if (Array.isArray(node)) {
                for (const item of node) visit(item);
                return;
            }
            if (typeof node !== 'object') return;
            if (
                node.type === 'VariableDeclarator' &&
                node.id &&
                node.id.type === 'Identifier' &&
                node.id.name === name &&
                node.init
            ) {
                const initChain = getMemberChain(node.init);
                if (initChain && initChain.includes('getFormContext')) {
                    found = true;
                    return;
                }
            }
            for (const [key, value] of Object.entries(node)) {
                if (key === 'parent') continue;
                if (value && typeof value === 'object') visit(value);
            }
        }
        visit(scope);
        return found;
    }

    if (receiver.type === 'MemberExpression' && !receiver.computed && receiver.property && receiver.property.type === 'Identifier') {
        return /formcontext/i.test(receiver.property.name);
    }

    if (receiver.type === 'CallExpression') {
        const parts = getMemberChain(receiver.callee);
        if (parts && parts[parts.length - 1] === 'getFormContext') return true;
    }

    return false;
}

function containsIdentifier(node, name) {
    if (!node || typeof node !== 'object') return false;
    if (Array.isArray(node)) return node.some((item) => containsIdentifier(item, name));
    if (node.type === 'Identifier') return node.name === name;
    for (const [key, value] of Object.entries(node)) {
        if (key === 'parent') continue;
        if (value && typeof value === 'object' && containsIdentifier(value, name)) return true;
    }
    return false;
}

function getFunctionScope(node) {
    let current = node.parent;
    while (current) {
        if (
            current.type === 'FunctionDeclaration' ||
            current.type === 'FunctionExpression' ||
            current.type === 'ArrowFunctionExpression' ||
            current.type === 'Program'
        ) {
            return current;
        }
        current = current.parent;
    }
    return null;
}

function hasGuardReference(scopeNode, name) {
    let found = false;

    function visit(node, inTest) {
        if (!node || found) return;
        if (Array.isArray(node)) {
            for (const item of node) visit(item, inTest);
            return;
        }
        if (typeof node !== 'object') return;

        if (
            (node.type === 'IfStatement' || node.type === 'ConditionalExpression' || node.type === 'WhileStatement' || node.type === 'DoWhileStatement') &&
            containsIdentifier(node.test, name)
        ) {
            found = true;
            return;
        }
        if (node.type === 'ForStatement' && node.test && containsIdentifier(node.test, name)) {
            found = true;
            return;
        }
        if (
            node.type === 'LogicalExpression' &&
            (node.operator === '&&' || node.operator === '||' || node.operator === '??') &&
            containsIdentifier(node.left, name)
        ) {
            found = true;
            return;
        }
        if (node.type === 'UnaryExpression' && node.operator === '!' && containsIdentifier(node.argument, name)) {
            found = true;
            return;
        }

        for (const [key, value] of Object.entries(node)) {
            if (key === 'parent') continue;
            if (value && typeof value === 'object') visit(value, inTest);
            if (found) return;
        }
    }

    visit(scopeNode, false);
    return found;
}

function findMemberAccessOnIdentifier(scopeNode, name) {
    let result = null;

    function visit(node) {
        if (!node || result) return;
        if (Array.isArray(node)) {
            for (const item of node) visit(item);
            return;
        }
        if (typeof node !== 'object') return;
        if (
            node.type === 'MemberExpression' &&
            node.object &&
            node.object.type === 'Identifier' &&
            node.object.name === name &&
            !node.optional
        ) {
            result = node;
            return;
        }
        for (const [key, value] of Object.entries(node)) {
            if (key === 'parent') continue;
            if (value && typeof value === 'object') visit(value);
            if (result) return;
        }
    }

    visit(scopeNode);
    return result;
}

function createRequireFormContextGuardRule() {
    return {
        meta: {
            type: 'problem',
            docs: {
                description: 'Require null guards for formContext.getAttribute and formContext.getControl results.',
            },
            schema: [],
            messages: {
                unguardedResult: 'formContext.{{ method }}(...) returns null when the column or control is not on the form; guard the result before using it.',
            },
        },
        create(context) {
            return {
                CallExpression(node) {
                    const callee = unwrapExpression(node.callee);
                    if (
                        !callee ||
                        callee.type !== 'MemberExpression' ||
                        callee.computed ||
                        !callee.property ||
                        callee.property.type !== 'Identifier' ||
                        !FORM_CONTEXT_METHODS.has(callee.property.name) ||
                        !node.arguments ||
                        node.arguments.length === 0
                    ) {
                        return;
                    }
                    if (!isFormContextReceiver(callee.object, node)) return;
                    const method = callee.property.name;

                    if (node.parent && node.parent.type === 'MemberExpression' && node.parent.object === node && !node.parent.optional) {
                        context.report({ node, messageId: 'unguardedResult', data: { method } });
                        return;
                    }

                    if (node.parent && node.parent.type === 'VariableDeclarator' && node.parent.init === node && node.parent.id && node.parent.id.type === 'Identifier') {
                        const name = node.parent.id.name;
                        const scope = getFunctionScope(node);
                        if (scope && !hasGuardReference(scope, name)) {
                            const usage = findMemberAccessOnIdentifier(scope, name);
                            if (usage) {
                                context.report({ node: usage, messageId: 'unguardedResult', data: { method } });
                            }
                        }
                    }
                },
            };
        },
    };
}

function createNoHardcodedGuidRule() {
    return {
        meta: {
            type: 'problem',
            docs: {
                description: 'Disallow hard-coded Dataverse record or environment GUIDs in web resources.',
            },
            schema: [
                {
                    type: 'object',
                    properties: {
                        allowed: {
                            type: 'array',
                            items: { type: 'string' },
                            uniqueItems: true,
                        },
                    },
                    additionalProperties: false,
                },
            ],
            messages: {
                hardcodedGuid: "Avoid hard-coded GUID '{{ guid }}'; load environment-specific IDs from configuration or use an alternate key.",
            },
        },
        create(context) {
            const options = (context.options && context.options[0]) || {};
            const allowed = new Set(
                (Array.isArray(options.allowed) ? options.allowed : [])
                    .map((value) => String(value).replace(/[{}]/g, '').toLowerCase()),
            );
            const filename = (context.filename || (context.getFilename && context.getFilename()) || '').replace(/\\/g, '/');
            const isTestFile = /(?:^|\/)(?:tests?|__tests__)\/|\.(?:test|spec)\.[cm]?[jt]sx?$/i.test(filename);

            function check(node, value) {
                if (isTestFile || typeof value !== 'string' || value.length === 0) return;
                if (!GUID_PATTERN.test(value)) return;
                const normalized = value.replace(/[{}]/g, '').toLowerCase();
                if (normalized === '00000000-0000-0000-0000-000000000000') return;
                if (allowed.has(normalized)) return;
                context.report({ node, messageId: 'hardcodedGuid', data: { guid: normalized } });
            }

            return {
                Literal(node) {
                    if (typeof node.value === 'string') check(node, node.value);
                },
                TemplateLiteral(node) {
                    if (node.expressions && node.expressions.length > 0) return;
                    const value = node.quasis
                        .map((quasi) => (quasi.value && (quasi.value.cooked ?? quasi.value.raw)) || '')
                        .join('');
                    check(node, value);
                },
            };
        },
    };
}

const plugin = {
    meta: {
        name: '@alm4dataverse/dataverse-analyzers',
        version: '0.2.1',
    },
    rules: {
        'no-unsafe-fetchxml': createRule('fetchxml'),
        'no-unsafe-odata-query': createRule('odata'),
        'no-query-in-loop': createNoQueryInLoopRule(),
        'no-leading-wildcard-filter': createNoLeadingWildcardFilterRule(),
        'require-query-select': createRequireQuerySelectRule(),
        'require-form-context-guard': createRequireFormContextGuardRule(),
        'no-hardcoded-guid': createNoHardcodedGuidRule(),
    },
};

export default plugin;
export { createRule };
