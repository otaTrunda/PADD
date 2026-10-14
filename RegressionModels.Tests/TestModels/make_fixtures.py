# Creates small linear ONNX models (y = X @ W + b) with known outputs, used as test fixtures for the C# ONNX loader.
import sys
import numpy as np
import onnx
from onnx import helper, numpy_helper, TensorProto

def linear_model(path, dtype, W, b):
    tensor_type = TensorProto.FLOAT if dtype == np.float32 else TensorProto.DOUBLE
    X = helper.make_tensor_value_info("X", tensor_type, ["N", W.shape[0]])
    Y = helper.make_tensor_value_info("Y", tensor_type, ["N", W.shape[1]])
    nodes = [helper.make_node("MatMul", ["X", "W"], ["XW"]), helper.make_node("Add", ["XW", "B"], ["Y"])]
    graph = helper.make_graph(nodes, "linear", [X], [Y],
                              [numpy_helper.from_array(W.astype(dtype), "W"), numpy_helper.from_array(b.astype(dtype), "B")])
    model = helper.make_model(graph, opset_imports=[helper.make_opsetid("", 13)])
    model.ir_version = 9
    onnx.checker.check_model(model)
    onnx.save(model, path)

out = sys.argv[1]
linear_model(f"{out}/linear_float.onnx", np.float32, np.array([[1, 0], [2, 1], [3, -1]]), np.array([0.5, 1]))
linear_model(f"{out}/linear_double.onnx", np.float64, np.array([[0.25], [-1], [2]]), np.array([3]))
print("written")
