nvcc brightwire.cu -use_fast_math -cubin -m 64 -arch compute_30 -code sm_30 -o brightwire.cubin
nvcc brightwire.cu -use_fast_math -ptx -m 64 -arch compute_30 -code sm_30 -o brightwire.ptx