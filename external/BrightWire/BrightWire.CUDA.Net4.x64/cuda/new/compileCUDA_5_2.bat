nvcc brightwire.cu -use_fast_math -cubin -m 64 -arch compute_52 -code sm_52 -o brightwire.cubin
nvcc brightwire.cu -use_fast_math -ptx -m 64 -arch compute_52 -code sm_52 -o brightwire.ptx
