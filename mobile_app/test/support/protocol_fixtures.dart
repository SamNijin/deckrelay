import 'dart:convert';
import 'dart:io';

final _fixtures =
    jsonDecode(File('../protocol/v1-examples.json').readAsStringSync())
        as Map<String, Object?>;

/// A payload from the contract that both applications test against.
Map<String, Object?> fixture(String name) =>
    _fixtures[name]! as Map<String, Object?>;
