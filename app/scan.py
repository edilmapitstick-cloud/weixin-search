import sys

from rapidocr_onnxruntime import RapidOCR
import cv2
engine=RapidOCR(intra_op_num_threads=3,inter_op_num_threads=1)
def scan(img):
    img=cv2.resize(img,None,fx=1.7,fy=1.7,interpolation=cv2.INTER_CUBIC)
    result,_=engine(img,use_cls=False)
    return [[round((b[0][1]+b[2][1])/3.4),s,round(c,3)] for b,s,c in result or []]
